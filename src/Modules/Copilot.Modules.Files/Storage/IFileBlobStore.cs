namespace Copilot.Modules.Files.Storage;

public interface IFileBlobStore
{
    Task<string?> PutAsync(Guid fileId, byte[] content, string mediaType, CancellationToken ct);

    Task<byte[]> GetAsync(string key, CancellationToken ct);

    Task<string?> PutObjectAsync(string key, byte[] content, string mediaType, CancellationToken ct);

    Task DeleteObjectAsync(string key, CancellationToken ct);
}
