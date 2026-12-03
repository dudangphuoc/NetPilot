using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Fields;

[Access(AccessKind.Authenticated)]
public sealed record UpdateProjectFieldCommand(Guid ProjectId, Guid FieldId, string? Name, int? Position) : ICommand<ProjectFieldView>;

public sealed class UpdateProjectFieldCommandHandler(IWriteSession db, IClock clock, ProjectAccess access, TaskNotifier notifier) : ICommandHandler<UpdateProjectFieldCommand, ProjectFieldView>
{
    public async ValueTask<ProjectFieldView> Handle(UpdateProjectFieldCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var field = await FieldRules.RequireAsync(db, project, c.FieldId, ct);
        if (field.Kind == FieldKinds.Builtin && c.Name is not null) throw FieldRules.Invalid("name", "Built-in fields keep their name");
        var name = c.Name is null ? field.Name : FieldRules.Name(c.Name);
        if (c.Position is < 0 or > 1000) throw FieldRules.Invalid("position", "0–1000");
        await FieldRules.RequireFreeNameAsync(db, project, name, field.Id, ct);
        await db.FieldUpdateAsync(project.WorkspaceId, field.Id, name, c.Position ?? field.Position, clock.UtcNow, ct);
        await notifier.NotifyAsync(db, project.WorkspaceId.ToString(), "", "field", ct);
        return await ProjectFieldsReader.GetAsync(db, project, field.Id, ct);
    }
}
