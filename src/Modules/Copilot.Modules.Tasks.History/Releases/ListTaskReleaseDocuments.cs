using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.read")]
public sealed record ListTaskReleaseDocumentsQuery(Guid WorkspaceId, Guid ReleaseId) : IQuery<List<ReleaseDocumentRow>>;

public sealed class ListTaskReleaseDocumentsQueryHandler(IReadSession db, ProjectAccess access)
    : IQueryHandler<ListTaskReleaseDocumentsQuery, List<ReleaseDocumentRow>>
{
    public async ValueTask<List<ReleaseDocumentRow>> Handle(ListTaskReleaseDocumentsQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        _ = await db.GetReleaseAsync(q.WorkspaceId, q.ReleaseId, ct) ?? throw new NotFoundException("TASKS_RELEASE_NOT_FOUND", "No such release");
        return await db.ListReleaseDocumentsAsync(q.WorkspaceId, q.ReleaseId, ct);
    }
}
