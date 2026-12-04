using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;

namespace Copilot.Modules.Tasks.Views;

[Access(AccessKind.Authenticated)]
public sealed record DeleteProjectViewCommand(Guid ProjectId, Guid ViewId) : ICommand<bool>;

public sealed class DeleteProjectViewCommandHandler(IWriteSession db, ProjectAccess access, TaskNotifier notifier) : ICommandHandler<DeleteProjectViewCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteProjectViewCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var view = await ViewRules.RequireAsync(db, project, c.ViewId, ct);
        if (await db.ViewCountAsync(project.WorkspaceId, project.Id, ct) <= 1)
            throw new ConflictException("TASKS_VIEW_LAST", "A project keeps at least one view");
        await db.ViewDeleteAsync(project.WorkspaceId, view.Id, ct);
        await notifier.NotifyAsync(db, project.WorkspaceId.ToString(), "", "view", ct);
        return true;
    }
}
