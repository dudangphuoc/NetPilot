namespace Copilot.Modules.Tasks.GitHub.App;

public sealed record TaskGitHubStatus(bool AppConfigured, bool KeysSaved, DateTimeOffset? KeysUpdatedAt, string? UserLogin, string AppId, string ClientId,
    bool ClientSecretSaved);
