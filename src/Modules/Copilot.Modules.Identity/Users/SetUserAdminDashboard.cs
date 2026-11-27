using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Users;

/// <summary>Lets a user into Admin Dashboard or keeps them in Chat only (instance admins).</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record SetUserAdminDashboardCommand(Guid UserId, bool AdminDashboard) : ICommand<bool>;

/// <summary>Handles <see cref="SetUserAdminDashboardCommand"/>.</summary>
public sealed class SetUserAdminDashboardCommandHandler(IWriteSession db) : ICommandHandler<SetUserAdminDashboardCommand, bool>
{
    public async ValueTask<bool> Handle(SetUserAdminDashboardCommand c, CancellationToken ct)
    {
        if (await db.GetUserAsync(c.UserId, ct) is null) throw new NotFoundException("IAM_USER_NOT_FOUND", "No such user");
        await db.SetUserAdminDashboardAsync(c.UserId, c.AdminDashboard, ct);
        return true;
    }
}
