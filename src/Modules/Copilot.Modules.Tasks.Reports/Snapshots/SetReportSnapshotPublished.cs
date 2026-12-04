using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Reports.Layouts;
using Copilot.Modules.Tasks.Reports.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.Snapshots;

[Access(AccessKind.Authenticated)]
public sealed record SetReportSnapshotPublishedCommand(Guid SnapshotId, bool Published) : ICommand<SnapshotRow>;

public sealed class SetReportSnapshotPublishedCommandHandler(IWriteSession db, LayoutScope scope, IClock clock)
    : ICommandHandler<SetReportSnapshotPublishedCommand, SnapshotRow>
{
    public async ValueTask<SnapshotRow> Handle(SetReportSnapshotPublishedCommand c, CancellationToken ct)
    {
        var snapshot = await db.SnapshotGetAsync(c.SnapshotId, ct) ?? throw NotFound();
        var owner = await scope.RequireAsync(snapshot.ProjectId, ProjectRole.Write, ct);
        if (snapshot.OwnerUserId is { } user && user != owner.UserId) throw NotFound();
        await db.SnapshotSetPublishedAsync(snapshot.Id, c.Published, clock.UtcNow, ct);
        return await db.SnapshotGetAsync(snapshot.Id, ct) ?? throw NotFound();
    }

    private static NotFoundException NotFound() => new("TASKS_REPORT_SNAPSHOT_NOT_FOUND", "No such report snapshot");
}
