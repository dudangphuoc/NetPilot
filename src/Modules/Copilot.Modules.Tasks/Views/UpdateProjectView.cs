using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Fields;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Views;

[Access(AccessKind.Authenticated)]
public sealed record UpdateProjectViewCommand(Guid ProjectId, Guid ViewId, string? Name, string? Layout, int? Position, ViewConfig? Config)
    : ICommand<ProjectView>;

public sealed class UpdateProjectViewCommandHandler(IWriteSession db, IClock clock, ProjectAccess access, TaskNotifier notifier) : ICommandHandler<UpdateProjectViewCommand, ProjectView>
{
    public async ValueTask<ProjectView> Handle(UpdateProjectViewCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var view = ProjectView.From(await ViewRules.RequireAsync(db, project, c.ViewId, ct));
        var name = c.Name is null ? view.Row.Name : ViewRules.Name(c.Name);
        var layout = c.Layout is null ? view.Row.Layout : ViewRules.Layout(c.Layout);
        if (c.Position is < 0 or > 1000) throw ViewRules.Invalid("position", "0–1000");
        var config = ViewRules.Normalize(layout, c.Config ?? view.Config, await ProjectFieldsReader.ListAsync(db, project, ct));
        await db.ViewUpdateAsync(project.WorkspaceId, view.Row.Id, name, layout, c.Position ?? view.Row.Position, ViewJsonContext.Write(config), clock.UtcNow, ct);
        await notifier.NotifyAsync(db, project.WorkspaceId.ToString(), "", "view", ct);
        return ProjectView.From(await ViewRules.RequireAsync(db, project, view.Row.Id, ct));
    }
}
