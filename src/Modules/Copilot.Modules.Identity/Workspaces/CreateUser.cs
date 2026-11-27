using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Workspaces;

/// <summary>Instance admin creates a user (sign-in methods arrive with Admin Dashboard in P1 1.8).</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record CreateUserCommand(string Email, string Name, string? InitialPassword = null, bool IsInstanceAdmin = false, bool AdminDashboard = true)
    : ICommand<Guid>;

/// <summary>Handles <see cref="CreateUserCommand"/>.</summary>
public sealed class CreateUserCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<CreateUserCommand, Guid>
{
    public async ValueTask<Guid> Handle(CreateUserCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("email", IdentityRules.IsEmail(c.Email), "Invalid email"), ("name", IdentityRules.IsName(c.Name), "1–80 characters"),
            ("initial_password", c.InitialPassword is null || Sessions.SessionPolicy.IsStrong(c.InitialPassword), $"At least {Sessions.SessionPolicy.MinPasswordLength} characters"));
        if (await db.FindUserByEmailAsync(c.Email, ct) is not null) throw new ConflictException("IAM_EMAIL_TAKEN", "A user with this email exists");
        var id = Ids.New();
        await db.InsertUserAsync(id, c.Email.Trim(), c.Name.Trim(), c.IsInstanceAdmin, clock.UtcNow, clock.UtcNow, ct);
        await db.SetUserAdminDashboardAsync(id, c.AdminDashboard || c.IsInstanceAdmin, ct);
        if (c.InitialPassword is not null) await db.SetPasswordAsync(id, PasswordHasher.Hash(c.InitialPassword), ct);
        return id;
    }
}
