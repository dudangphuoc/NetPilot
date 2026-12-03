using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Settings;

[RequiresPermission("tasks.admin")]
public sealed record SaveTaskGitHubSettingsCommand(Guid WorkspaceId, string Mode, string Token, string WebhookSecret) : ICommand<TaskGitHubSettings>
{
    public override string ToString() => $"SaveTaskGitHubSettingsCommand({WorkspaceId}, {Mode}, sealed)";
}

public sealed class SaveTaskGitHubSettingsCommandHandler(IWriteSession db, TaskPolicies policies, ICurrentUser user, IClock clock, WorkspaceSettingsStore settings, GitHubClient client)
    : ICommandHandler<SaveTaskGitHubSettingsCommand, TaskGitHubSettings>
{
    public async ValueTask<TaskGitHubSettings> Handle(SaveTaskGitHubSettingsCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.GitHub, ct);
        var old = await settings.GetAsync(db, c.WorkspaceId, ct);
        var mode = c.Mode.Trim().ToLowerInvariant();
        var token = c.Token.Trim() is { Length: > 0 } t ? t : null;
        var secret = c.WebhookSecret.Trim() is { Length: > 0 } w ? w : old.WebhookSecret;
        Dictionary<string, string> errors = [];
        if (mode is not (WorkspaceGitHubSettings.App or WorkspaceGitHubSettings.TokenMode)) errors["mode"] = "app or token";
        if (token is not null && !TokenShape(token)) errors["token"] = "A GitHub personal access token: ghp_… or github_pat_… (fine-grained)";
        if (mode == WorkspaceGitHubSettings.TokenMode && token is null && old.Token is null) errors["token"] = "Token mode needs a personal access token";
        if (secret is not null && secret.Length is < 16 or > 256) errors["webhook_secret"] = "16 to 256 characters";
        if (mode == WorkspaceGitHubSettings.TokenMode && secret is null) errors["webhook_secret"] = "Token mode needs a webhook secret (16 to 256 characters)";
        if (errors.Count > 0) throw new ValidationException(errors);
        var login = token is null ? old.TokenLogin : await LoginAsync(token, ct);
        var now = clock.UtcNow;
        var next = new WorkspaceGitHubSettings(mode, token ?? old.Token, login, secret, now);
        await settings.SaveAsync(db, c.WorkspaceId, next, user.UserId, now, ct);
        return TaskGitHubSettings.Of(next);
    }

    private static bool TokenShape(string token) =>
        token.Length <= 255 && (token.StartsWith("ghp_", StringComparison.Ordinal) || token.StartsWith("github_pat_", StringComparison.Ordinal))
        && token.All(ch => char.IsAsciiLetterOrDigit(ch) || ch == '_');

    private async Task<string> LoginAsync(string token, CancellationToken ct)
    {
        try { return await GitHubCall.RunAsync(() => client.UserLoginAsync(token, ct)); }
        catch (PreconditionException e) when (e.Reason == "TASKS_GITHUB_ACCESS")
        {
            throw new ValidationException(new Dictionary<string, string> { ["token"] = $"GitHub refused this token: {e.Message}" });
        }
    }
}
