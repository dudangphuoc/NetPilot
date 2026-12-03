using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Fields;

[Access(AccessKind.Authenticated)]
public sealed record CreateProjectFieldCommand(Guid ProjectId, string Name, string Kind) : ICommand<ProjectFieldView>;

public sealed class CreateProjectFieldCommandHandler(IWriteSession db, IClock clock, ProjectAccess access, TaskNotifier notifier) : ICommandHandler<CreateProjectFieldCommand, ProjectFieldView>
{
    public async ValueTask<ProjectFieldView> Handle(CreateProjectFieldCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var kind = (c.Kind ?? "").Trim().ToLowerInvariant();
        if (!FieldKinds.IsCreatable(kind)) throw FieldRules.Invalid("kind", "One of status, iteration, number, date, text, single_select, sub_issues_progress");
        var name = FieldRules.Name(c.Name);
        var id = Ids.New();
        await FieldRules.RequireFreeNameAsync(db, project, name, id, ct);
        if (kind is FieldKinds.Status or FieldKinds.Iteration or FieldKinds.SubIssuesProgress && await db.FieldKindCountAsync(project.WorkspaceId, project.Id, kind, ct) > 0)
            throw FieldRules.Invalid("kind", $"The project already has a {kind} field");
        var settings = kind == FieldKinds.Iteration ? """{"duration_days":14}""" : "{}";
        await db.FieldInsertAsync(id, project.WorkspaceId, project.Id, name, kind, settings, clock.UtcNow, ct);
        await notifier.NotifyAsync(db, project.WorkspaceId.ToString(), "", "field", ct);
        return await ProjectFieldsReader.GetAsync(db, project, id, ct);
    }
}
