using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Modules.Identity.Access;
using Npgsql;

namespace Copilot.Modules.Identity.Users;

/// <summary>Delete a user who has no work data (sessions, keys and memberships go with them); a user with runs, threads
/// or files is refused with IAM_USER_HAS_DATA — disable them instead (instance admins, never yourself).</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record DeleteUserCommand(Guid UserId) : ICommand<bool>;

/// <summary>Handles <see cref="DeleteUserCommand"/>.</summary>
public sealed class DeleteUserCommandHandler(IWriteSession db, ICurrentUser user) : ICommandHandler<DeleteUserCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteUserCommand c, CancellationToken ct)
    {
        UserAdmin.NotSelf(user, c.UserId, "delete");
        await UserAdmin.RequireAsync(db, c.UserId, ct);
        try { await db.DeleteUserAsync(c.UserId, ct); }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new ConflictException("IAM_USER_HAS_DATA", "This user has conversations, runs or files; disable the account instead");
        }
        return true;
    }
}
