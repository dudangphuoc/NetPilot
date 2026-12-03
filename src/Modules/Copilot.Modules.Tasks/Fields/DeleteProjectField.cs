using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Fields;

[Access(AccessKind.Authenticated)]
public sealed record DeleteProjectFieldCommand(Guid ProjectId, Guid FieldId) : ICommand<bool>;

public sealed class DeleteProjectFieldCommandHandler(IWriteSession db, ProjectAccess access, TaskNotifier notifier) : ICommandHandler<DeleteProjectFieldCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteProjectFieldCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var field = await FieldRules.RequireAsync(db, project, c.FieldId, ct);
        if (!FieldKinds.IsDeletable(field.Kind))
            throw new ConflictException("TASKS_FIELD_PROTECTED", $"The {field.Kind} field \"{field.Name}\" cannot be deleted");
        await db.FieldDeleteAsync(project.WorkspaceId, field.Id, ct);
        await notifier.NotifyAsync(db, project.WorkspaceId.ToString(), "", "field", ct);
        return true;
    }
}
