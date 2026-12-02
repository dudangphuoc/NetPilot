namespace Copilot.Modules.Knowledge.Stores;

public interface IVectorStore
{
    Task EnsureAsync(CancellationToken ct);

    Task ReplaceSourceAsync(Guid workspaceId, SourceMeta source, IReadOnlyList<VectorChunk> chunks, CancellationToken ct);

    Task DeleteSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct);

    Task<List<VectorHit>> SearchAsync(Guid workspaceId, Guid? userId, Guid? threadId, float[] vector, int limit, CancellationToken ct);

    Task<List<VectorChunk>> ExportSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct);

    Task<long> CountAsync(Guid workspaceId, CancellationToken ct);

    Task DropWorkspaceAsync(Guid workspaceId, CancellationToken ct);
}
