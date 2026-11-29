using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Persistence;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Files.Commands;

[Access(AccessKind.Authenticated)]
public sealed record GetFileQuery(Guid FileId) : IQuery<FileContentRow>;

public sealed class GetFileQueryHandler(IReadSession db, ICurrentUser user, IFileBlobStore blobs) : IQueryHandler<GetFileQuery, FileContentRow>
{
    public async ValueTask<FileContentRow> Handle(GetFileQuery q, CancellationToken ct) =>
        await FileBytes.LoadAsync(await db.GetFileAsync(q.FileId, user.RequireUser(), ct) ?? throw new NotFoundException("FILE_NOT_FOUND", "No such file"), blobs, ct);
}
