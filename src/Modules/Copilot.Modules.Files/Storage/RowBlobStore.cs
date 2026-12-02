namespace Copilot.Modules.Files.Storage;

public sealed class RowBlobStore : IFileBlobStore
{
    public Task<string?> PutAsync(Guid fileId, byte[] content, string mediaType, CancellationToken ct) => Task.FromResult<string?>(null);

    public Task<byte[]> GetAsync(string key, CancellationToken ct) =>
        throw new InvalidOperationException($"File object {key} is in an object store but Files:Store is not s3");

    public Task<string?> PutObjectAsync(string key, byte[] content, string mediaType, CancellationToken ct) => Task.FromResult<string?>(null);

    public Task DeleteObjectAsync(string key, CancellationToken ct) => Task.CompletedTask;
}
