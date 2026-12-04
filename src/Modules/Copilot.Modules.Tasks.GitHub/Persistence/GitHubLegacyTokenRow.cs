namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record GitHubLegacyTokenRow(Guid WorkspaceId, byte[] Token, string TokenLogin, byte[] WebhookSecret, int KeyVersion, Guid? UpdatedBy)
{
    public override string ToString() => $"GitHubLegacyTokenRow({WorkspaceId}, {TokenLogin}, sealed)";
}
