using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Persistence;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Attachments;

[Access(AccessKind.Authenticated)]
public sealed record GetTaskAttachmentFileQuery(Guid FileId) : IQuery<FileContentRow>;

public sealed class GetTaskAttachmentFileQueryHandler(IReadSession db, ICurrentUser user, ProjectAccess access, FileStore files)
    : IQueryHandler<GetTaskAttachmentFileQuery, FileContentRow>
{
    public async ValueTask<FileContentRow> Handle(GetTaskAttachmentFileQuery q, CancellationToken ct)
    {
        _ = user.RequireUser();
        var workspace = await db.AttachmentFileWorkspaceAsync(q.FileId, ct) ?? throw NotFound();
        if (await db.ProjectWorkspaceKindAsync(workspace, ct) != "project") throw NotFound();
        await access.RequireWorkspaceAsync(workspace, ProjectRole.Read, ct);
        return await files.GetInWorkspaceAsync(workspace, q.FileId, ct) ?? throw NotFound();
    }

    private static NotFoundException NotFound() => new("FILE_NOT_FOUND", "No such file");
}
