namespace Copilot.Modules.Files.Storage;

/// <summary>Where file bytes live (FIX-12): in the row (default) or in an object store. PutAsync returns the
/// object key, or null when the bytes stay in the row.</summary>
public interface IFileBlobStore
{
    Task<string?> PutAsync(Guid fileId, byte[] content, string mediaType, CancellationToken ct);

    Task<byte[]> GetAsync(string key, CancellationToken ct);
}
