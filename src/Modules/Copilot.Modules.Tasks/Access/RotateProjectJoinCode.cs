using Copilot.Cqrs;
using Copilot.Data;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record RotateProjectJoinCodeCommand(Guid ProjectId, bool Enabled) : ICommand<string>;

public sealed class RotateProjectJoinCodeCommandHandler(IWriteSession db, ProjectAccess access) : ICommandHandler<RotateProjectJoinCodeCommand, string>
{
    public async ValueTask<string> Handle(RotateProjectJoinCodeCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Owner, ct);
        var code = c.Enabled ? JoinCodes.New() : null;
        await db.ProjectJoinCodeSetAsync(project.Id, code, ct);
        return code ?? "";
    }
}
