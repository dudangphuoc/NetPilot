using System.Security.Cryptography;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.App;

[Access(AccessKind.InstanceAdmin)]
public sealed record SaveTaskGitHubAppCommand(string PrivateKeyPem, string WebhookSecret, string? ClientSecret) : ICommand<bool>
{
    public override string ToString() => "SaveTaskGitHubAppCommand(sealed)";
}

public sealed class SaveTaskGitHubAppCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, AppSecretStore secrets, GitHubAppAuth auth)
    : ICommandHandler<SaveTaskGitHubAppCommand, bool>
{
    public async ValueTask<bool> Handle(SaveTaskGitHubAppCommand c, CancellationToken ct)
    {
        var pem = c.PrivateKeyPem.Trim();
        var secret = c.WebhookSecret.Trim();
        Dictionary<string, string> errors = [];
        if (!ValidKey(pem)) errors["private_key_pem"] = "A PEM RSA private key of the GitHub App";
        if (secret.Length is < 16 or > 256) errors["webhook_secret"] = "16 to 256 characters";
        if (c.ClientSecret?.Trim().Length > 256) errors["client_secret"] = "At most 256 characters";
        if (errors.Count > 0) throw new ValidationException(errors);
        var client = c.ClientSecret?.Trim() is { Length: > 0 } s ? s : null;
        await secrets.SaveAsync(db, new AppSecrets(pem, secret, client), user.UserId, clock.UtcNow, ct);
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
