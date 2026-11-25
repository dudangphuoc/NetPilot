using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Keys;

/// <summary>Create a cpk_ API key for the caller, optionally limited to one workspace; the token is returned
/// once.</summary>
[Access(AccessKind.Authenticated)]
public sealed record CreateApiKeyCommand(string Name, Guid? KeyWorkspaceId = null) : ICommand<IssuedKey>;

/// <summary>Handles <see cref="CreateApiKeyCommand"/>.</summary>
public sealed class CreateApiKeyCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, TokenService tokens, WorkspaceAuthorizer auth)
    : ICommandHandler<CreateApiKeyCommand, IssuedKey>
{
    public async ValueTask<IssuedKey> Handle(CreateApiKeyCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("name", IdentityRules.IsName(c.Name), "1–80 characters"));
        if (user.KeyWorkspaceId is not null) throw new ForbiddenException("IAM_KEY_SCOPED", "A workspace API key cannot create API keys");
        if (c.KeyWorkspaceId is { } ws) await auth.RequireAsync(ws, "workspace.read", ct);
        var token = TokenService.New("cpk_");
        var id = Ids.New();
        await db.InsertApiKeyAsync(id, user.RequireUser(), c.KeyWorkspaceId, c.Name.Trim(), tokens.Hash(token), IdentityRules.Hint(token), clock.UtcNow, ct);
        return new IssuedKey(id, token);
    }
}
