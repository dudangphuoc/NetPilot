using System.Security.Cryptography;
using System.Text;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Context;

public sealed class ContextWriter(IServiceScopeFactory scopes, ContextItems items, IClock clock) : IContextWriter
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public async Task RequireTargetAsync(Guid packId, Guid workspaceId, string connectorScope, Guid? ownerUserId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var pack = await scope.ServiceProvider.GetRequiredService<IReadSession>().ContextGetPackAsync(packId, ct) ?? throw ContextRules.NotFound();
        var visible = pack.Layer switch
        {
            ContextLayers.Shared => true,
            ContextLayers.Workspace => pack.WorkspaceId == workspaceId,
            _ => pack.WorkspaceId == workspaceId && ownerUserId is not null && pack.OwnerUserId == ownerUserId,
        };
        if (!visible) throw ContextRules.NotFound();
        var expected = connectorScope switch
        {
            ConnectorScopes.Instance => ContextLayers.Shared,
            ConnectorScopes.Workspace => ContextLayers.Workspace,
            ConnectorScopes.Private => ContextLayers.Personal,
            _ => "",
        };
        if (pack.Layer != expected)
            throw new InvalidArgumentException("KNOWLEDGE_CONTEXT_TARGET", $"a {connectorScope} connector writes into a {(expected.Length > 0 ? expected : "matching")} context pack, not a {pack.Layer} one");
    }

    public async Task<IReadOnlyList<ConnectorSourceRow>> ConnectorItemsAsync(Guid packId, Guid connectorId, int limit, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IReadSession>().ContextConnectorItemsAsync(packId, connectorId, Math.Max(1, limit), ct);
    }

    public async Task<DocumentSync> SyncAsync(Guid packId, Guid connectorId, Guid actorId, ConnectorDocument document, ConnectorSourceRow? existing,
        CancellationToken ct)
    {
        if (document.MediaType is not ("text/markdown" or "text/plain")) return new(DocumentOutcome.Unsupported, existing?.Id);
        if (existing is not null && existing.Version == document.Version) return new(DocumentOutcome.Unchanged, existing.Id);
        var bytes = await document.ReadAsync(ct);
        if (bytes.Length > ContextRules.MaxContentBytes) throw ContextRules.Limit($"{document.ExternalId}: at most {ContextRules.MaxContentBytes} bytes");
        var content = Decode(document.ExternalId, bytes);
        if (existing is not null && existing.DocumentSha256 == Convert.ToHexStringLower(SHA256.HashData(bytes)))
        {
            await WriteAsync(db => db.ContextSetExternalVersionAsync(existing.Id, document.Version, ct));
            return new(DocumentOutcome.Unchanged, existing.Id);
        }
        var saved = await WriteAsync(db => items.SaveAsync(db, new ContextItemInput(packId, null, document.ExternalId, null, null, null, content, actorId,
            connectorId, document.Version), ct));
        return new(saved.Outcome, saved.Item.Id);
    }

    public Task<bool> DeleteAsync(Guid packId, Guid connectorId, Guid itemId, CancellationToken ct) =>
        WriteAsync(async db =>
        {
            if (await db.ContextLockPackAsync(packId, ct) is null) return false;
            if (await db.ContextDeleteConnectorItemAsync(itemId, packId, connectorId, clock.UtcNow, ct) == 0) return false;
            await db.ContextDeleteChunksAsync(itemId, ct);
            await db.ContextBumpPackAsync(packId, clock.UtcNow, ct);
            return true;
        });

    public Task<int> DetachAsync(Guid packId, Guid connectorId, CancellationToken ct) => WriteAsync(db => db.ContextDetachConnectorAsync(packId, connectorId, ct));

    private static string Decode(string externalId, byte[] bytes)
    {
        try { return StrictUtf8.GetString(bytes); }
        catch (DecoderFallbackException) { throw new InvalidArgumentException("KNOWLEDGE_CONTEXT_ENCODING", $"{externalId}: not valid UTF-8"); }
    }

    private async Task<T> WriteAsync<T>(Func<IWriteSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        await db.BeginAsync(CancellationToken.None);
        var result = await body(db);
        await db.CommitAsync(CancellationToken.None);
        return result;
    }

    private Task<bool> WriteAsync(Func<IWriteSession, Task> body) => WriteAsync(async db =>
    {
        await body(db);
        return true;
    });
}
