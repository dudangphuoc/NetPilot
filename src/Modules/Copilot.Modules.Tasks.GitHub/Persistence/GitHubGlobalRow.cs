namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record GitHubGlobalRow(Guid Id, string Name, string Kind, string AppId, string ClientId, string TokenLogin, bool ClientSecretSaved,
    DateTimeOffset UpdatedAt, int Projects, bool WebhookSecretSaved, int PollMinutes, DateTimeOffset? LastSyncedAt, DateTimeOffset? NextSyncAt);
