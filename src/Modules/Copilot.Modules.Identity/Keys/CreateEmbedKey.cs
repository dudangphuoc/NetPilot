using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Keys;

/// <summary>Create a cpe_ embed key for the chat widget: one agent, allowed origins, rate limit (20/06 §3).</summary>
[RequiresPermission("embed.manage")]
public sealed record CreateEmbedKeyCommand(Guid WorkspaceId, string Agent, string Name, string[] AllowedOrigins, int RatePerMinute) : ICommand<IssuedKey>;

/// <summary>Handles <see cref="CreateEmbedKeyCommand"/>.</summary>
public sealed class CreateEmbedKeyCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, TokenService tokens) : ICommandHandler<CreateEmbedKeyCommand, IssuedKey>
{
    public async ValueTask<IssuedKey> Handle(CreateEmbedKeyCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("agent", IdentityRules.IsSlug(c.Agent), "Invalid agent key"), ("name", IdentityRules.IsName(c.Name), "1–80 characters"),
            ("allowed_origins", c.AllowedOrigins.Length is > 0 and <= 20 && c.AllowedOrigins.All(IdentityRules.IsOrigin), "1–20 origins like https://app.example.com"),
            ("rate_per_minute", c.RatePerMinute is >= 1 and <= 600, "1–600"));
        var token = TokenService.New("cpe_");
        var id = Ids.New();
        string[] origins = [.. c.AllowedOrigins.Select(o => o.TrimEnd('/').ToLowerInvariant()).Distinct()];
        await db.InsertEmbedKeyAsync(id, c.WorkspaceId, c.Agent, c.Name.Trim(), tokens.Hash(token), IdentityRules.Hint(token), origins, c.RatePerMinute,
            user.RequireUser(), clock.UtcNow, ct);
        return new IssuedKey(id, token);
    }
}
