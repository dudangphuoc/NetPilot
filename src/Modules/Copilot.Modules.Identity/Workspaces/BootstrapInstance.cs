using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Workspaces;

/// <summary>First start: create the instance admin, a first workspace (owner) and an API key shown once.</summary>
[Access(AccessKind.Internal)]
public sealed record BootstrapInstanceCommand(string Email, string Name, string WorkspaceSlug, string WorkspaceName, string? Password = null) : ICommand<BootstrapResult>;

/// <summary>Handles <see cref="BootstrapInstanceCommand"/>.</summary>
public sealed class BootstrapInstanceCommandHandler(IWriteSession db, IClock clock, TokenService tokens) : ICommandHandler<BootstrapInstanceCommand, BootstrapResult>
{
    public async ValueTask<BootstrapResult> Handle(BootstrapInstanceCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("email", IdentityRules.IsEmail(c.Email), "Invalid email"), ("name", IdentityRules.IsName(c.Name), "1–80 characters"),
            ("workspace_slug", IdentityRules.IsSlug(c.WorkspaceSlug), "Invalid slug"), ("workspace_name", IdentityRules.IsName(c.WorkspaceName), "1–80 characters"),
            ("password", c.Password is null || Sessions.SessionPolicy.IsStrong(c.Password), $"At least {Sessions.SessionPolicy.MinPasswordLength} characters"));
        if (await db.CountUsersAsync(ct) > 0) throw new ConflictException("IAM_ALREADY_BOOTSTRAPPED", "The instance already has users");
        var now = clock.UtcNow;
        var (userId, workspaceId, keyId) = (Ids.New(), Ids.New(), Ids.New());
        await db.InsertUserAsync(userId, c.Email.Trim(), c.Name.Trim(), true, now, now, ct);
        if (c.Password is not null) await db.SetPasswordAsync(userId, PasswordHasher.Hash(c.Password), ct);
        await db.InsertWorkspaceAsync(workspaceId, c.WorkspaceSlug, c.WorkspaceName.Trim(), now, ct);
        await db.UpsertMemberAsync(workspaceId, userId, Roles.Owner, now, ct);
        var token = TokenService.New("cpk_");
        await db.InsertApiKeyAsync(keyId, userId, null, "bootstrap", tokens.Hash(token), IdentityRules.Hint(token), now, ct);
        return new BootstrapResult(userId, workspaceId, token);
    }
}
