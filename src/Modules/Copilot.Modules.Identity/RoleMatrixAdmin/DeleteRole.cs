using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.RoleMatrixAdmin;

[Access(AccessKind.InstanceAdmin)]
public sealed record DeleteRoleCommand(string Name) : ICommand<bool>;

public sealed class DeleteRoleCommandHandler(IWriteSession db, RoleMatrix matrix, IAfterCommit after) : ICommandHandler<DeleteRoleCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteRoleCommand c, CancellationToken ct)
    {
        if (await db.DeleteRoleAsync(c.Name, ct) == 0)
            throw new ConflictException("IAM_ROLE_IN_USE", "Built-in roles and roles held by members or open invites cannot be deleted");
        after.Enqueue("iam.roles", _ => { matrix.Invalidate(); return Task.CompletedTask; });
        return true;
    }
}
