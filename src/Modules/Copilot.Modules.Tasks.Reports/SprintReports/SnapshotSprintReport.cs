using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Reports.Persistence;
using Copilot.Modules.Tasks.Reports.Snapshots;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.SprintReports;

[Access(AccessKind.Authenticated)]
public sealed record SnapshotSprintReportCommand(Guid ProjectId, Guid? SprintId) : ICommand<SnapshotRow>;

public sealed class SnapshotSprintReportCommandHandler(IWriteSession db, IMediator mediator, ProjectAccess access, IClock clock)
    : ICommandHandler<SnapshotSprintReportCommand, SnapshotRow>
{
    public const string LayoutKey = "sprint-report";

    public async ValueTask<SnapshotRow> Handle(SnapshotSprintReportCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Write, ct);
        var report = await mediator.Query(new GetSprintReportQuery(project.Id, c.SprintId), ct);
        var sprint = report.Sprint ?? throw new NotFoundException("TASKS_SPRINT_NOT_FOUND", "The project has no sprints");
        var id = Ids.New();
        await db.SnapshotInsertAsync(id, project.Id, null, LayoutKey, sprint.StartsOn, sprint.EndsOn, SprintReportJson.Write(report).ToJsonString(), clock.UtcNow, ct);
        return await db.SnapshotGetAsync(id, ct) ?? throw new NotFoundException("TASKS_REPORT_SNAPSHOT_NOT_FOUND", "No such report snapshot");
    }
}
