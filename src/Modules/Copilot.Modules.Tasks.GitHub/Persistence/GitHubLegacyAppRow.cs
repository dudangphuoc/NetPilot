namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record GitHubLegacyAppRow(Guid WorkspaceId, string AppId, string ClientId, byte[] PrivateKey, byte[] WebhookSecret, byte[]? ClientSecret,
    int KeyVersion, Guid? UpdatedBy)
{
    public override string ToString() => $"GitHubLegacyAppRow({WorkspaceId}, {AppId}, sealed)";
}
