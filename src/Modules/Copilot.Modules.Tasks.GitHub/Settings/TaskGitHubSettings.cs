namespace Copilot.Modules.Tasks.GitHub.Settings;

public sealed record TaskGitHubSettings(string Mode, bool TokenSaved, string TokenLogin, bool WebhookSecretSaved, DateTimeOffset? UpdatedAt)
{
    public static TaskGitHubSettings Of(WorkspaceGitHubSettings s) => new(s.Mode, s.Token is not null, s.TokenLogin ?? "", s.WebhookSecret is not null, s.UpdatedAt);
}
