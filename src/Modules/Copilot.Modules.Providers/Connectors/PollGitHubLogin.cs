using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Providers.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Providers.Connectors;

/// <summary>One poll of a device-flow sign-in; early polls answer Pending without calling GitHub. On approval
/// the user's connection is created (or its tokens replaced) with the configured models.</summary>
[Access(AccessKind.Authenticated)]
public sealed record PollGitHubLoginCommand(Guid LoginId) : ICommand<GitHubLoginPolled>;

/// <summary>Handles <see cref="PollGitHubLoginCommand"/>.</summary>
public sealed class PollGitHubLoginCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, GitHubOptions options, GitHubDeviceFlow flow, SecretBox box)
    : ICommandHandler<PollGitHubLoginCommand, GitHubLoginPolled>
{
    public async ValueTask<GitHubLoginPolled> Handle(PollGitHubLoginCommand c, CancellationToken ct)
    {
        var userId = user.RequireUser();
        var login = await db.GetConnectorLoginAsync(c.LoginId, userId, ct) ?? throw new NotFoundException("CONNECTOR_LOGIN_NOT_FOUND", "No such sign-in");
        var now = clock.UtcNow;
        if (login.ExpiresAt <= now) return await EndAsync(userId, login.Id, LoginStatus.Expired, ct);
        if (login.NextPollAt > now) return new(LoginStatus.Pending, null, "");
        var result = await flow.PollAsync(box.Open(login.DeviceCode, login.KeyVersion, login.Id), now, ct);
        switch (result.Outcome)
        {
            case "Pending":
            case "SlowDown":
                var interval = login.IntervalSeconds + (result.Outcome == "SlowDown" ? 5 : 0);
                await db.SetConnectorLoginPollAsync(login.Id, interval, now.AddSeconds(interval), ct);
                return new(LoginStatus.Pending, null, "");
            case "Denied": return await EndAsync(userId, login.Id, LoginStatus.Denied, ct);
            case "Expired": return await EndAsync(userId, login.Id, LoginStatus.Expired, ct);
        }
        var account = "@" + await flow.AccountAsync(result.Tokens!.AccessToken, ct);
        var connection = await SaveAsync(userId, result.Tokens, account, now, ct);
        await db.DeleteConnectorLoginsAsync(userId, login.Id, now, ct);
        return new(LoginStatus.Connected, connection, account);
    }

    private async Task<GitHubLoginPolled> EndAsync(Guid userId, Guid loginId, LoginStatus status, CancellationToken ct)
    {
        await db.DeleteConnectorLoginsAsync(userId, loginId, clock.UtcNow, ct);
        return new(status, null, "");
    }

    /// <summary>Reconnecting replaces the tokens of the existing connection, so model choices and usage stay.</summary>
    private async Task<Guid> SaveAsync(Guid userId, GitHubTokens tokens, string account, DateTimeOffset now, CancellationToken ct)
    {
        if (await db.FindUserConnectorAsync(userId, ProviderType.GithubCopilot, ct) is { } existing)
        {
            await db.RotateConnectionKeyAsync(existing.Id, box.Seal(tokens.ToJson(), existing.Id), box.CurrentVersion, account, now, ct);
            return existing.Id;
        }
        var id = Ids.New();
        await db.InsertConnectionAsync(id, OwnerKind.User, null, userId, "GitHub Copilot", ProviderProtocol.Chat, ProviderType.GithubCopilot, GitHubOptions.Endpoint,
            box.Seal(tokens.ToJson(), id), box.CurrentVersion, account, options.DefaultModel, userId, now, ct);
        foreach (var (model, tier) in options.Models)
            await db.UpsertModelAsync(id, model, tier, null, null, true, null, null, ct);
        return id;
    }
}
