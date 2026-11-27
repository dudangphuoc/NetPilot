using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.RoleMatrixAdmin;

/// <summary>Delete a custom role nobody holds (instance admins); built-in roles stay.</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record DeleteRoleCommand(string Name) : ICommand<bool>;

/// <summary>Handles <see cref="DeleteRoleCommand"/>.</summary>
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
