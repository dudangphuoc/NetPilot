using System.Security.Cryptography;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Files.Storage;

public sealed class FileStore(IServiceScopeFactory scopes, IClock clock, IFileBlobStore blobs)
{
    public const int MaxBytes = 25 * 1024 * 1024;

    public async Task<StoredFile> SaveAsync(Guid userId, Guid? workspaceId, string name, string mediaType, byte[] content, string source, CancellationToken ct)
    {
        Validate(name, content);
        var id = Ids.New();
        var key = await blobs.PutAsync(id, content, MediaTypes.Normalize(mediaType, name), ct);
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().InsertFileAsync(id, workspaceId, userId, name, MediaTypes.Normalize(mediaType, name),
            content.Length, Convert.ToHexStringLower(SHA256.HashData(content)), source, key is null ? content : null, key, clock.UtcNow, ct);
        return new StoredFile(id, name, MediaTypes.Normalize(mediaType, name), content.Length);
    }

    public async Task<FileContentRow> GetAsync(Guid userId, Guid id, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var row = await scope.ServiceProvider.GetRequiredService<IReadSession>().GetFileAsync(id, userId, ct)
            ?? throw new NotFoundException("FILE_NOT_FOUND", $"No file {id}");
        return await FileBytes.LoadAsync(row, blobs, ct);
    }

    public async Task<FileContentRow?> GetInWorkspaceAsync(Guid workspaceId, Guid id, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var row = await scope.ServiceProvider.GetRequiredService<IReadSession>().GetWorkspaceFileAsync(id, workspaceId, ct);
        return row is null ? null : await FileBytes.LoadAsync(row, blobs, ct);
    }

    public async Task<FileRow?> InfoInWorkspaceAsync(Guid workspaceId, Guid id, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IReadSession>().GetWorkspaceFileInfoAsync(id, workspaceId, ct);
    }

    public async Task<List<StoredFile>> InfosAsync(Guid userId, IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var rows = await scope.ServiceProvider.GetRequiredService<IReadSession>().FileInfosAsync([.. ids], userId, ct);
        return [.. rows.Select(f => new StoredFile(f.Id, f.Name, f.MediaType, f.SizeBytes))];
    }

    public async Task DeleteAsync(Guid userId, Guid fileId, CancellationToken ct)
    {
        string? key;
        await using (var scope = scopes.CreateAsyncScope())
            key = await scope.ServiceProvider.GetRequiredService<IWriteSession>().DeleteFileAsync(fileId, userId, clock.UtcNow, ct);
        if (key is not null) await blobs.DeleteObjectAsync(key, ct);
    }

    public static void Validate(string name, byte[] content)
    {
        if (name.Trim().Length is 0 or > 255 || name.IndexOfAny(['/', '\\', '\0']) >= 0)
            throw new ValidationException(new Dictionary<string, string> { ["name"] = "1–255 characters, no path separators" });
        if (content.Length > MaxBytes) throw new ValidationException(new Dictionary<string, string> { ["content"] = "files are limited to 25 MB" });
    }
}
