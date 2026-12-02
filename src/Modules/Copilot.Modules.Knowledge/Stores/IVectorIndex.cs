using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Stores;

public interface IVectorIndex
{
    Task ReplaceSourceAsync(ClaimedSource source, IReadOnlyList<ChunkInput> chunks, CancellationToken ct);

    Task DeleteSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct);

    Task<Dictionary<string, string>> ExistingEmbeddingsAsync(Guid workspaceId, string[] hashes, CancellationToken ct);

    Task<List<HitRow>> SearchAsync(Guid workspaceId, Guid? userId, Guid? threadId, string vector, int limit, CancellationToken ct);
}
