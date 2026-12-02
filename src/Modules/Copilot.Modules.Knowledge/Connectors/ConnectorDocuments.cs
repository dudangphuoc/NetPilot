using System.Security.Cryptography;
using Copilot.Data;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Knowledge.Context;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Connectors;

public sealed class ConnectorDocuments(IServiceScopeFactory scopes, FileStore files, KnowledgeQuotas quotas, IVectorIndex vectors, IGraphIndex graph,
    ChunkPackStore packs, IContextWriter contexts, IClock clock)
{
    public async Task<List<ConnectorSourceRow>> ExistingAsync(Guid workspaceId, Guid connectorId, Guid? contextPackId, int limit, CancellationToken ct) =>
        contextPackId is { } pack ? [.. await contexts.ConnectorItemsAsync(pack, connectorId, limit, ct)]
            : await ReadAsync(db => db.ConnectorSourcesAsync(workspaceId, connectorId, limit, ct));

    public async Task<ConnectorSourceRow?> FindAsync(ConnectorRow connector, string externalId, CancellationToken ct) =>
        connector.ContextPackId is { } pack
            ? (await contexts.ConnectorItemsAsync(pack, connector.Id, int.MaxValue, ct)).FirstOrDefault(i => string.Equals(i.ExternalId, externalId, StringComparison.Ordinal))
            : await ReadAsync(db => db.GetConnectorSourceAsync(connector.WorkspaceId, connector.Id, externalId, ct));

    public async Task<DocumentSync> SyncAsync(ConnectorRow connector, ConnectorDocument document, ConnectorSourceRow? existing, CancellationToken ct)
    {
        if (connector.ContextPackId is { } pack) return await contexts.SyncAsync(pack, connector.Id, connector.CreatedBy, document, existing, ct);
        if (!KnowledgeStore.Indexable(document.MediaType)) return new(DocumentOutcome.Unsupported, existing?.Id);
        if (existing is not null && existing.Version == document.Version) return new(DocumentOutcome.Unchanged, existing.Id);
        var content = await document.ReadAsync(ct);
        var sha = Convert.ToHexStringLower(SHA256.HashData(content));
        if (existing is not null) return await ChangeAsync(connector, document, existing, content, sha, ct);
        await quotas.RequireRoomAsync(connector.WorkspaceId, ct);
        var file = await files.SaveAsync(connector.CreatedBy, connector.WorkspaceId, document.Name, document.MediaType, content, "upload", ct);
        ConnectorSourceRow? current;
        Guid? previous = null;
        try
        {
            var id = Ids.New();
            if (await WriteAsync(db => db.InsertConnectorSourceAsync(id, connector.WorkspaceId, connector.Id, file.Id, SourceName(document.ExternalId),
                    file.MediaType, document.ExternalId, document.Version, sha, clock.UtcNow, ct)) == 1)
                return new(DocumentOutcome.Added, id);
            current = await ReadAsync(db => db.GetConnectorSourceAsync(connector.WorkspaceId, connector.Id, document.ExternalId, ct));
            if (current is not null) previous = await PointAsync(connector, document, current, file, sha, ct);
        }
        catch
        {
            await files.DeleteAsync(connector.CreatedBy, file.Id, CancellationToken.None);
            throw;
        }
        return await SettleAsync(connector, current, file, previous);
    }

    public Task<bool> DeleteAsync(Guid workspaceId, Guid connectorId, Guid? contextPackId, ConnectorSourceRow source, CancellationToken ct) =>
        contextPackId is { } pack ? contexts.DeleteAsync(pack, connectorId, source.Id, ct) : DeleteAsync(workspaceId, connectorId, source, ct);

    public async Task<bool> DeleteAsync(Guid workspaceId, Guid connectorId, ConnectorSourceRow source, CancellationToken ct)
    {
        if (await WriteAsync(db => db.DeleteConnectorSourceAsync(workspaceId, source.Id, connectorId, clock.UtcNow, ct)) == 0) return false;
        await vectors.DeleteSourceAsync(workspaceId, source.Id, CancellationToken.None);
        await graph.DeleteSourceAsync(workspaceId, source.Id, CancellationToken.None);
        await packs.DeleteAsync(workspaceId, source.Id, CancellationToken.None);
        await files.DeleteAsync(source.CreatedBy, source.FileId, CancellationToken.None);
        return true;
    }

    public static string SourceName(string externalId) => externalId.Length > 255 ? externalId[..255] : externalId;

    private async Task<DocumentSync> ChangeAsync(ConnectorRow connector, ConnectorDocument document, ConnectorSourceRow existing, byte[] content, string sha,
        CancellationToken ct)
    {
        if (existing.DocumentSha256 == sha)
        {
            await WriteAsync(db => db.SetSourceVersionAsync(connector.WorkspaceId, existing.Id, document.Version, ct));
            return new(DocumentOutcome.Unchanged, existing.Id);
        }
        if (existing.Status == "processing") return new(DocumentOutcome.Busy, existing.Id);
        await quotas.RequireRoomAsync(connector.WorkspaceId, ct);
        var file = await files.SaveAsync(connector.CreatedBy, connector.WorkspaceId, document.Name, document.MediaType, content, "upload", ct);
        Guid? previous;
        try { previous = await PointAsync(connector, document, existing, file, sha, ct); }
        catch
        {
            await files.DeleteAsync(connector.CreatedBy, file.Id, CancellationToken.None);
            throw;
        }
        return await SettleAsync(connector, existing, file, previous);
    }

    private Task<Guid?> PointAsync(ConnectorRow connector, ConnectorDocument document, ConnectorSourceRow existing, StoredFile file, string sha,
        CancellationToken ct) =>
        WriteAsync(db => db.UpdateConnectorSourceAsync(connector.WorkspaceId, existing.Id, connector.Id, file.Id, SourceName(document.ExternalId), file.MediaType,
            document.Version, sha, clock.UtcNow, ct));

    private async Task<DocumentSync> SettleAsync(ConnectorRow connector, ConnectorSourceRow? existing, StoredFile file, Guid? previous)
    {
        if (existing is null || previous is not { } oldFile)
        {
            await files.DeleteAsync(connector.CreatedBy, file.Id, CancellationToken.None);
            return new(DocumentOutcome.Busy, existing?.Id);
        }
        await files.DeleteAsync(existing.CreatedBy, oldFile, CancellationToken.None);
        return new(DocumentOutcome.Updated, existing.Id);
    }

    private async Task<T> ReadAsync<T>(Func<IReadSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IReadSession>());
    }

    private async Task<T> WriteAsync<T>(Func<IWriteSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IWriteSession>());
    }
}
