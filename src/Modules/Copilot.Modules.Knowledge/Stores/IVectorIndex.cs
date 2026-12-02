using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Stores;

public interface IVectorIndex
{
    Task ReplaceSourceAsync(Guid workspaceId, SourceMeta source, IReadOnlyList<VectorChunk> chunks, CancellationToken ct);

    Task DeleteSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct);

    Task<Dictionary<string, float[]>> ReusableEmbeddingsAsync(Guid workspaceId, string[] hashes, CancellationToken ct);

    Task<List<HitRow>> SearchAsync(Guid workspaceId, Guid? userId, Guid? threadId, float[] vector, int limit, CancellationToken ct);

    Task<List<VectorChunk>> ChunksAsync(Guid workspaceId, SourceMeta source, int limit, CancellationToken ct);
}
