namespace Copilot.Modules.Tasks.GitHub.App;

public sealed record AppSecrets(string AppId, string ClientId, string PrivateKeyPem, string WebhookSecret, string? ClientSecret, DateTimeOffset? UpdatedAt = null)
{
    public bool Available => AppId.Length > 0 && ClientId.Length > 0;

    public override string ToString() => "AppSecrets(sealed)";
}
