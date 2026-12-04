using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.SprintReports;

[Access(AccessKind.Authenticated)]
public sealed record GetSprintReportQuery(Guid ProjectId, Guid? SprintId) : IQuery<SprintReport>;

public sealed class GetSprintReportQueryHandler(IReadSession db, ProjectAccess access, ITaskReleaseSource releases, IClock clock) : IQueryHandler<GetSprintReportQuery, SprintReport>
{
    public async ValueTask<SprintReport> Handle(GetSprintReportQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        var sprints = await db.SprintReportSprintsAsync(project.WorkspaceId, project.Id, ct);
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var sprint = Pick(sprints, q.SprintId, today);
        if (sprint is null) return new SprintReport(null, sprints, [], [], "", clock.UtcNow);
        var rows = await db.SprintReportItemsAsync(project.WorkspaceId, sprint.Id, ct);
        var found = (await releases.LatestForItemsAsync(project.WorkspaceId, project.Id, [.. rows.Select(r => r.Id)], ct)).ToDictionary(r => r.ItemId);
        rows = [.. rows.Select(r => found.TryGetValue(r.Id, out var x)
            ? r with { ReleaseVersion = x.Version, ReleaseTitle = x.Title, ReleaseStatus = x.Status, ReleaseAt = x.PublishedAt }
            : r)];
        var lines = rows.Select(r => Line(r, sprint, today)).ToList();
        var next = sprints.FirstOrDefault(s => s.StartsOn > sprint.StartsOn)?.Name ?? "";
        return new SprintReport(sprint, sprints, lines, SprintReportRisks.Find(lines, sprint, today), next, clock.UtcNow);
    }

    private static SprintReportLine Line(SprintReportItemRow row, SprintReportSprintRow sprint, DateOnly today)
    {
        var released = SprintReleaseReasons.Released(row, sprint);
        return new SprintReportLine(row, released, SprintReleaseReasons.Progress(row, released), SprintReleaseReasons.Reason(row, sprint, today));
    }

    private static SprintReportSprintRow? Pick(List<SprintReportSprintRow> sprints, Guid? id, DateOnly today)
    {
        if (id is { } wanted)
            return sprints.FirstOrDefault(s => s.Id == wanted) ?? throw new NotFoundException("TASKS_SPRINT_NOT_FOUND", "No such sprint in the project");
        return sprints.FirstOrDefault(s => s.State == "active") ?? sprints.LastOrDefault(s => s.StartsOn <= today) ?? sprints.FirstOrDefault();
    }
}
