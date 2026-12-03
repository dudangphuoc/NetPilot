using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Fields;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Views;

[Access(AccessKind.Authenticated)]
public sealed record CreateProjectViewCommand(Guid ProjectId, string Name, string Layout, ViewConfig? Config) : ICommand<ProjectView>;

public sealed class CreateProjectViewCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, ProjectAccess access, TaskNotifier notifier)
    : ICommandHandler<CreateProjectViewCommand, ProjectView>
{
    public async ValueTask<ProjectView> Handle(CreateProjectViewCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var name = ViewRules.Name(c.Name);
        var layout = ViewRules.Layout(c.Layout);
        var config = ViewRules.Normalize(layout, c.Config, await ProjectFieldsReader.ListAsync(db, project, ct));
        var id = Ids.New();
        await db.ViewInsertAsync(id, project.WorkspaceId, project.Id, name, layout, ViewJsonContext.Write(config), user.UserId, clock.UtcNow, ct);
        await notifier.NotifyAsync(db, project.WorkspaceId.ToString(), "", "view", ct);
        return ProjectView.From(await ViewRules.RequireAsync(db, project, id, ct));
    }
}
