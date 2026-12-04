namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record GitHubGlobalSecretRow(Guid Id, string Name, string Kind, string? AppId, string? ClientId, byte[]? PrivateKey, byte[]? ClientSecret,
    byte[]? Token, string? TokenLogin, byte[]? WebhookSecret, int KeyVersion, int PollMinutes)
{
    public override string ToString() => $"GitHubGlobalSecretRow({Id}, {Name}, {Kind}, sealed)";
}
