using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Fields;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Public;

[Access(AccessKind.Authenticated)]
public sealed record SetFieldPublicHiddenCommand(Guid ProjectId, Guid FieldId, bool Hidden) : ICommand<List<Guid>>;

public sealed class SetFieldPublicHiddenCommandHandler(IWriteSession db, ProjectAccess access, IClock clock) : ICommandHandler<SetFieldPublicHiddenCommand, List<Guid>>
{
    public async ValueTask<List<Guid>> Handle(SetFieldPublicHiddenCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        if (await db.PublicFieldHiddenSetAsync(c.Hidden, clock.UtcNow, project.WorkspaceId, project.Id, c.FieldId, ct) == 0) throw FieldRules.NotFound();
        return [.. (await db.PublicHiddenFieldsAsync(project.WorkspaceId, project.Id, ct)).Select(r => r.Id)];
    }
}
