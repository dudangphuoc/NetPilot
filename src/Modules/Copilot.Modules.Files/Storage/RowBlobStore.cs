namespace Copilot.Modules.Files.Storage;

/// <summary>Default driver: bytes stay in files.files.content.</summary>
public sealed class RowBlobStore : IFileBlobStore
{
    public Task<string?> PutAsync(Guid fileId, byte[] content, string mediaType, CancellationToken ct) => Task.FromResult<string?>(null);

    public Task<byte[]> GetAsync(string key, CancellationToken ct) =>
        throw new InvalidOperationException($"File object {key} is in an object store but Files:Store is not s3");
}
