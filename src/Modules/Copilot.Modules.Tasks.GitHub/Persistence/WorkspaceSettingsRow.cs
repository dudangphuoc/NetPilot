namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record WorkspaceSettingsRow(string Mode, byte[]? Token, string? TokenLogin, byte[]? WebhookSecret, int KeyVersion, DateTimeOffset UpdatedAt);
