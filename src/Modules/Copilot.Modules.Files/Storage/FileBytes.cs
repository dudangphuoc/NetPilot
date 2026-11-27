using Copilot.Modules.Files.Persistence;

namespace Copilot.Modules.Files.Storage;

/// <summary>Turns a row into a file with its bytes, reading the object store when the row only holds a key.</summary>
public static class FileBytes
{
    public static async Task<FileContentRow> LoadAsync(FileDataRow row, IFileBlobStore blobs, CancellationToken ct) =>
        new(row.Id, row.WorkspaceId, row.Name, row.MediaType, row.SizeBytes, row.Source, row.CreatedAt,
            row.Content ?? await blobs.GetAsync(row.BlobKey!, ct));
}
