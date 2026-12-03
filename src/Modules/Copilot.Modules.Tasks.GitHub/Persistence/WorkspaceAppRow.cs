namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record WorkspaceAppRow(string AppId, string ClientId, byte[] PrivateKey, byte[] WebhookSecret, byte[]? ClientSecret, int KeyVersion,
    DateTimeOffset UpdatedAt);
