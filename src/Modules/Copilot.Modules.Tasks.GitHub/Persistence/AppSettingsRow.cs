namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record AppSettingsRow(byte[] PrivateKey, byte[] WebhookSecret, byte[]? ClientSecret, int KeyVersion, DateTimeOffset UpdatedAt, string? AppId,
    string? ClientId);
