using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Identity.Users;

/// <summary>Edit name, email, instance admin and Admin Dashboard access of a user (instance admins; not your own
/// admin flag).</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record UpdateUserCommand(Guid UserId, string Name, string Email, bool IsInstanceAdmin, bool AdminDashboard) : ICommand<bool>;

/// <summary>Handles <see cref="UpdateUserCommand"/>.</summary>
public sealed class UpdateUserCommandHandler(IWriteSession db, ICurrentUser user) : ICommandHandler<UpdateUserCommand, bool>
{
    public async ValueTask<bool> Handle(UpdateUserCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("email", IdentityRules.IsEmail(c.Email), "Invalid email"), ("name", IdentityRules.IsName(c.Name), "1–80 characters"));
        var row = await UserAdmin.RequireAsync(db, c.UserId, ct);
        if (row.IsInstanceAdmin && !c.IsInstanceAdmin) UserAdmin.NotSelf(user, c.UserId, "remove instance admin from");
        if (!string.Equals(row.Email, c.Email.Trim(), StringComparison.OrdinalIgnoreCase) && await db.FindUserByEmailAsync(c.Email, ct) is not null)
            throw new ConflictException("IAM_EMAIL_TAKEN", "A user with this email exists");
        await db.UpdateUserAdminAsync(c.UserId, c.Name.Trim(), c.Email.Trim(), c.IsInstanceAdmin, c.AdminDashboard, ct);
        return true;
    }
}
