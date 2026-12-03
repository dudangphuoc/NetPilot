using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.App;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Login;

[Access(AccessKind.Authenticated)]
public sealed record PollTaskGitHubLoginCommand(Guid LoginId) : ICommand<TaskGitHubLoginPolled>;

public sealed class PollTaskGitHubLoginCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, GitHubDeviceFlow flow, GitHubClient client,
    UserTokens tokens, SecretBox box, AppSecretStore secrets) : ICommandHandler<PollTaskGitHubLoginCommand, TaskGitHubLoginPolled>
{
    public async ValueTask<TaskGitHubLoginPolled> Handle(PollTaskGitHubLoginCommand c, CancellationToken ct)
    {
        var userId = user.RequireUser();
        var login = await db.GetUserLoginAsync(c.LoginId, userId, ct) ?? throw new NotFoundException("TASKS_GITHUB_LOGIN_NOT_FOUND", "No such sign-in");
        var now = clock.UtcNow;
        if (login.ExpiresAt <= now || login.WorkspaceId is null) return await EndAsync(userId, login.Id, TaskGitHubLoginPolled.Expired, ct);
        if (login.NextPollAt > now) return new(TaskGitHubLoginPolled.Pending, "");
        var workspaceId = login.WorkspaceId.Value;
        var app = await secrets.RequireAsync(db, workspaceId, ct);
        var result = await GitHubCall.RunAsync(() => flow.PollAsync(app.ClientId, box.Open(login.DeviceCode, login.KeyVersion, login.Id), now, ct));
        switch (result.Outcome)
        {
            case "Pending":
            case "SlowDown":
                var interval = login.IntervalSeconds + (result.Outcome == "SlowDown" ? 5 : 0);
                await db.SetUserLoginPollAsync(login.Id, userId, interval, now.AddSeconds(interval), ct);
                return new(TaskGitHubLoginPolled.Pending, "");
            case "Denied": return await EndAsync(userId, login.Id, TaskGitHubLoginPolled.Denied, ct);
            case "Expired": return await EndAsync(userId, login.Id, TaskGitHubLoginPolled.Expired, ct);
        }
        var account = await GitHubCall.RunAsync(() => client.UserLoginAsync(result.Tokens!.AccessToken, ct));
        await tokens.SaveAsync(db, workspaceId, userId, account, result.Tokens!, ct);
        await db.DeleteUserLoginsAsync(userId, login.Id, now, ct);
        return new(TaskGitHubLoginPolled.Connected, account);
    }

    private async Task<TaskGitHubLoginPolled> EndAsync(Guid userId, Guid loginId, string status, CancellationToken ct)
    {
        await db.DeleteUserLoginsAsync(userId, loginId, clock.UtcNow, ct);
        return new(status, "");
    }
}
