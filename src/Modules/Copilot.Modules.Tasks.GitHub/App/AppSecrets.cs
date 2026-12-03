namespace Copilot.Modules.Tasks.GitHub.App;

public sealed record AppSecrets(string PrivateKeyPem, string WebhookSecret, string? ClientSecret)
{
    public static readonly Guid Owner = new("5f1d3c7e-9a2b-4c61-8e0d-7b4a2f6c9e13");

    public override string ToString() => "AppSecrets(sealed)";
}
