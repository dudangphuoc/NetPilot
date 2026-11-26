using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Persistence;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Files.Commands;

/// <summary>One of the caller's files with its bytes (download).</summary>
[Access(AccessKind.Authenticated)]
public sealed record GetFileQuery(Guid FileId) : IQuery<FileContentRow>;

/// <summary>Handles <see cref="GetFileQuery"/>.</summary>
public sealed class GetFileQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<GetFileQuery, FileContentRow>
{
    public async ValueTask<FileContentRow> Handle(GetFileQuery q, CancellationToken ct) =>
        await db.GetFileAsync(q.FileId, user.RequireUser(), ct) ?? throw new NotFoundException("FILE_NOT_FOUND", "No such file");
}
