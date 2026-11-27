using System.Security.Cryptography;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Persistence;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Files.Commands;

/// <summary>Upload an attachment (≤ 25 MB) owned by the caller, optionally inside one of their workspaces.</summary>
[Access(AccessKind.Authenticated)]
public sealed record UploadFileCommand(Guid? WorkspaceId, string Name, string MediaType, byte[] Content) : ICommand<StoredFile>;

/// <summary>Handles <see cref="UploadFileCommand"/>.</summary>
public sealed class UploadFileCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, WorkspaceAuthorizer auth, IFileBlobStore blobs) : ICommandHandler<UploadFileCommand, StoredFile>
{
    public async ValueTask<StoredFile> Handle(UploadFileCommand c, CancellationToken ct)
    {
        var userId = user.RequireUser();
        FileStore.Validate(c.Name, c.Content);
        if (c.WorkspaceId is { } ws) await auth.RequireAsync(ws, "workspace.read", ct);
        var id = Ids.New();
        var mediaType = MediaTypes.Normalize(c.MediaType, c.Name);
        var key = await blobs.PutAsync(id, c.Content, mediaType, ct);
        await db.InsertFileAsync(id, c.WorkspaceId, userId, c.Name.Trim(), mediaType, c.Content.Length, Convert.ToHexStringLower(SHA256.HashData(c.Content)),
            "upload", key is null ? c.Content : null, key, clock.UtcNow, ct);
        return new StoredFile(id, c.Name.Trim(), mediaType, c.Content.Length);
    }
}
