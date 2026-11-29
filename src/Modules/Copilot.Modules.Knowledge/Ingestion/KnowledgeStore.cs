using Copilot.Data;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Ingestion;

public sealed class KnowledgeStore(IServiceScopeFactory scopes, IClock clock)
{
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
