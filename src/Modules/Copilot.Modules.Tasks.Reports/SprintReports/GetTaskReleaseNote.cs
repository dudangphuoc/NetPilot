using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Reports.SprintReports;

[Access(AccessKind.Authenticated)]
public sealed record GetTaskReleaseNoteQuery(Guid ItemId) : IQuery<string>;

public sealed class GetTaskReleaseNoteQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<GetTaskReleaseNoteQuery, string>
{
    public async ValueTask<string> Handle(GetTaskReleaseNoteQuery q, CancellationToken ct)
    {
        var row = await db.ReleaseNoteGetAsync(q.ItemId, ct);
        if (row?.ProjectId is not { } projectId) throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var project = await access.RequireAsync(projectId, ProjectRole.Read, ct);
        return project.WorkspaceId == row.WorkspaceId ? row.Note : throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
    }
}
