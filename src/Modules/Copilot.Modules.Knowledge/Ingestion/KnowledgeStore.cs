using Copilot.Data;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Ingestion;

/// <summary>Queues documents for the knowledge pipeline: workspace sources (Admin Dashboard) or a chat thread's
/// attachments (searchable only in that thread). Images are skipped: the vision plugin reads them.</summary>
public sealed class KnowledgeStore(IServiceScopeFactory scopes, IClock clock)
{
    /// <summary>Owner set = a private source of that user (C-41); null = shared with the workspace. Instance-wide =
    /// searched from every workspace (C-48).</summary>
    public async Task<Guid> EnqueueAsync(Guid workspaceId, Guid? threadId, StoredFile file, Guid userId, CancellationToken ct, Guid? owner = null,
        bool instanceWide = false)
    {
        var id = Ids.New();
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().InsertSourceAsync(id, workspaceId, threadId, file.Id, file.Name, file.MediaType, userId,
            clock.UtcNow, owner, instanceWide, ct);
        return id;
    }

    public static bool Indexable(string mediaType) => !MediaTypes.IsImage(mediaType) && mediaType != "application/zip";
}
