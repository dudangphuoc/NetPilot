using Copilot.Data;

namespace Copilot.Modules.Knowledge.Persistence;

public static partial class PackSql
{
    [SqlQuery("Knowledge/GetPack.sql")]
    public static partial Task<PackRow?> GetPackAsync(this IReadSession db, Guid workspaceId, Guid sourceId, CancellationToken ct);

    [SqlQuery("Knowledge/UpsertPack.sql")]
    public static partial Task<string?> UpsertPackAsync(this IWriteSession db, Guid workspaceId, Guid sourceId, string contentHash, int chunks, long bytes, string? blobKey,
        byte[]? content, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/DeletePack.sql")]
    public static partial Task<string?> DeletePackAsync(this IWriteSession db, Guid workspaceId, Guid sourceId, CancellationToken ct);

    [SqlQuery("Knowledge/PackStamp.sql")]
    public static partial Task<PackStampRow?> PackStampAsync(this IReadSession db, Guid workspaceId, Guid sourceId, CancellationToken ct);

    [SqlQuery("Knowledge/InsertPackIfAbsent.sql")]
    public static partial Task<int> InsertPackIfAbsentAsync(this IWriteSession db, Guid workspaceId, Guid sourceId, string contentHash, int chunks, long bytes,
        string? blobKey, byte[]? content, DateTimeOffset now, CancellationToken ct);
}
