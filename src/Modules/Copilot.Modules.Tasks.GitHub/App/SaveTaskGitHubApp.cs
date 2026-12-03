using System.Security.Cryptography;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.App;

[Access(AccessKind.InstanceAdmin)]
public sealed record SaveTaskGitHubAppCommand(string AppId, string ClientId, string PrivateKeyPem, string WebhookSecret, string? ClientSecret) : ICommand<bool>
{
    public override string ToString() => $"SaveTaskGitHubAppCommand({AppId}, {ClientId}, sealed)";
}

public sealed class SaveTaskGitHubAppCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, AppSecretStore secrets, GitHubAppAuth auth)
    : ICommandHandler<SaveTaskGitHubAppCommand, bool>
{
    public async ValueTask<bool> Handle(SaveTaskGitHubAppCommand c, CancellationToken ct)
    {
        var old = await secrets.FindAsync(db, ct);
        var (appId, clientId) = (c.AppId.Trim(), c.ClientId.Trim());
        var pem = c.PrivateKeyPem.Trim() is { Length: > 0 } p ? p : old?.PrivateKeyPem ?? "";
        var secret = c.WebhookSecret.Trim() is { Length: > 0 } w ? w : old?.WebhookSecret ?? "";
        var client = c.ClientSecret?.Trim() is { Length: > 0 } s ? s : old?.ClientSecret;
        Dictionary<string, string> errors = [];
        if (appId.Length is 0 or > 40 || !appId.All(char.IsAsciiDigit)) errors["app_id"] = "The numeric App ID shown on the GitHub App page";
        if (clientId.Length is 0 or > 100 || !clientId.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '.' or '_' or '-'))
            errors["client_id"] = "The Client ID shown on the GitHub App page (Iv1.… or Iv23…)";
        if (!ValidKey(pem)) errors["private_key_pem"] = "A PEM RSA private key of the GitHub App";
        if (secret.Length is < 16 or > 256) errors["webhook_secret"] = "16 to 256 characters";
        if (client?.Length > 256) errors["client_secret"] = "At most 256 characters";
        if (errors.Count > 0) throw new ValidationException(errors);
        await secrets.SaveAsync(db, new AppSecrets(appId, clientId, pem, secret, client), user.UserId, clock.UtcNow, ct);
        auth.Forget();
        return true;
    }

    private static bool ValidKey(string pem)
    {
        if (pem.Length is 0 or > 16_384) return false;
        try
        {
            GitHubJwt.Validate(pem);
            return true;
        }
        catch (Exception e) when (e is CryptographicException or ArgumentException) { return false; }
    }
}
