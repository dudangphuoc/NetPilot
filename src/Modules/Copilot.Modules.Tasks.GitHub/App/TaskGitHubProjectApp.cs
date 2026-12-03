namespace Copilot.Modules.Tasks.GitHub.App;

public sealed record TaskGitHubProjectApp(bool Configured, string AppId, string ClientId, bool PrivateKeySaved, bool WebhookSecretSaved, bool ClientSecretSaved,
    DateTimeOffset? UpdatedAt, string UserLogin, string WebhookPath)
{
    public static string PathOf(Guid workspaceId) => $"/api/webhooks/github/app/{workspaceId}";

    public static TaskGitHubProjectApp Of(Guid workspaceId, AppSecrets? app, string? userLogin) => new(app?.Available == true, app?.AppId ?? "",
        app?.ClientId ?? "", app?.PrivateKeyPem.Length > 0, app?.WebhookSecret.Length > 0, app?.ClientSecret is not null, app?.UpdatedAt, userLogin ?? "",
        PathOf(workspaceId));
}
