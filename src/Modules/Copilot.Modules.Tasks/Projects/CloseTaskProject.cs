using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Projects;

[Access(AccessKind.Authenticated)]
public sealed record CloseTaskProjectCommand(Guid ProjectId, bool Closed = true) : ICommand<ProjectDetailRow>;

public sealed class CloseTaskProjectCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, TaskNotifier notifier)
    : ICommandHandler<CloseTaskProjectCommand, ProjectDetailRow>
{
    public async ValueTask<ProjectDetailRow> Handle(CloseTaskProjectCommand c, CancellationToken ct)
    {
        var p = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var now = clock.UtcNow;
        await db.ProjectSetClosedAsync(p.WorkspaceId, p.Id, c.Closed ? p.ClosedAt ?? now : null, now, ct);
        await notifier.NotifyAsync(db, p.WorkspaceId.ToString(), "", "member", ct);
        return await db.ProjectGetAsync(p.Id, user.UserId, ct) ?? throw ProjectAccess.NotFound();
    }
}
