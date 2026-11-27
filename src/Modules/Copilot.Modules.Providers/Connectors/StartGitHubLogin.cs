using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Providers.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Providers.Connectors;

/// <summary>Begin "connect GitHub Copilot" (C-36): asks GitHub for a device code; the user types the code at
/// verification_uri, the client polls PollGitHubLogin.</summary>
[Access(AccessKind.Authenticated)]
public sealed record StartGitHubLoginCommand : ICommand<GitHubLoginStarted>;

/// <summary>Handles <see cref="StartGitHubLoginCommand"/>.</summary>
public sealed class StartGitHubLoginCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, GitHubOptions options, GitHubDeviceFlow flow, SecretBox box)
    : ICommandHandler<StartGitHubLoginCommand, GitHubLoginStarted>
{
    public async ValueTask<GitHubLoginStarted> Handle(StartGitHubLoginCommand c, CancellationToken ct)
    {
        var userId = user.RequireUser();
        if (!options.Available) throw new ConflictException("CONNECTOR_DISABLED", "This server has no GitHub App or connector sidecar configured");
        var code = await flow.StartAsync(ct);
        var id = Ids.New();
        var now = clock.UtcNow;
        var expires = now.AddSeconds(code.ExpiresInSeconds);
        await db.DeleteConnectorLoginsAsync(userId, id, now, ct);
        await db.InsertConnectorLoginAsync(id, userId, box.Seal(code.Code, id), box.CurrentVersion, code.IntervalSeconds, now.AddSeconds(code.IntervalSeconds), expires, now, ct);
        return new(id, code.UserCode, code.VerificationUri, code.IntervalSeconds, expires);
    }
}
