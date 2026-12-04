using Copilot.Data;

namespace Copilot.Modules.Files.Persistence;

public static partial class FilesSql
{
    [SqlQuery("Files/InsertFile.sql")]
    public static partial Task InsertFileAsync(this IWriteSession db, Guid id, Guid? workspaceId, Guid userId, string name, string mediaType, int sizeBytes,
        string sha256, string source, byte[]? content, string? blobKey, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Files/GetFile.sql")]
    public static partial Task<FileDataRow?> GetFileAsync(this IReadSession db, Guid id, Guid userId, CancellationToken ct);

    [SqlQuery("Files/GetWorkspaceFile.sql")]
    public static partial Task<FileDataRow?> GetWorkspaceFileAsync(this IReadSession db, Guid id, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Files/GetWorkspaceFileInfo.sql")]
    public static partial Task<FileRow?> GetWorkspaceFileInfoAsync(this IReadSession db, Guid id, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Files/FileInfos.sql")]
    public static partial Task<List<FileRow>> FileInfosAsync(this IReadSession db, Guid[] ids, Guid userId, CancellationToken ct);

    [SqlQuery("Files/DeleteFile.sql")]
    public static partial Task<string?> DeleteFileAsync(this IWriteSession db, Guid id, Guid userId, DateTimeOffset now, CancellationToken ct);
}
