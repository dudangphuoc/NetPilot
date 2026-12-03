using System.Security.Cryptography;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.App;

[RequiresPermission("tasks.admin")]
public sealed record SaveTaskGitHubProjectAppCommand(Guid WorkspaceId, string AppId, string ClientId, string PrivateKeyPem, string WebhookSecret,
    string? ClientSecret) : ICommand<TaskGitHubProjectApp>
{
    public override string ToString() => $"SaveTaskGitHubProjectAppCommand({WorkspaceId}, {AppId}, {ClientId}, sealed)";
}

public sealed class SaveTaskGitHubProjectAppCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, AppSecretStore secrets,
    GitHubAppAuth auth) : ICommandHandler<SaveTaskGitHubProjectAppCommand, TaskGitHubProjectApp>
{
    public async ValueTask<TaskGitHubProjectApp> Handle(SaveTaskGitHubProjectAppCommand c, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Admin, ct);
        var old = await secrets.FindAsync(db, c.WorkspaceId, ct);
        var app = new AppSecrets(c.AppId.Trim(), c.ClientId.Trim(), c.PrivateKeyPem.Trim() is { Length: > 0 } p ? p : old?.PrivateKeyPem ?? "",
            c.WebhookSecret.Trim() is { Length: > 0 } w ? w : old?.WebhookSecret ?? "", c.ClientSecret?.Trim() is { Length: > 0 } s ? s : old?.ClientSecret);
        Validate(app);
        var now = clock.UtcNow;
        await secrets.SaveAsync(db, c.WorkspaceId, app, user.UserId, now, ct);
        auth.Forget(c.WorkspaceId);
        var token = user.UserId is { } userId ? await db.GetUserTokenAsync(c.WorkspaceId, userId, ct) : null;
        return TaskGitHubProjectApp.Of(c.WorkspaceId, app with { UpdatedAt = now }, token?.Login);
    }

    private static void Validate(AppSecrets app)
    {
        Dictionary<string, string> errors = [];
        if (app.AppId.Length is 0 or > 40 || !app.AppId.All(char.IsAsciiDigit)) errors["app_id"] = "The numeric App ID shown on the GitHub App page";
        if (app.ClientId.Length is 0 or > 100 || !app.ClientId.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '.' or '_' or '-'))
            errors["client_id"] = "The Client ID shown on the GitHub App page (Iv1.… or Iv23…)";
        if (!ValidKey(app.PrivateKeyPem)) errors["private_key_pem"] = "A PEM RSA private key of the GitHub App";
        if (app.WebhookSecret.Length is < 16 or > 256) errors["webhook_secret"] = "16 to 256 characters";
        if (app.ClientSecret?.Length > 256) errors["client_secret"] = "At most 256 characters";
        if (errors.Count > 0) throw new ValidationException(errors);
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
