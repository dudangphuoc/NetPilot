using System.Security.Cryptography;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Global;

[Access(AccessKind.Authenticated)]
public sealed record SaveGlobalGitHubConnectionCommand(Guid? Id, string Name, string Kind, string AppId, string ClientId, string PrivateKeyPem,
    string ClientSecret, string Token, string WebhookSecret, int PollMinutes = 0) : ICommand<Guid>
{
    public override string ToString() => $"SaveGlobalGitHubConnectionCommand({Id}, {Name}, {Kind}, {AppId}, sealed)";
}

public sealed class SaveGlobalGitHubConnectionCommandHandler(IWriteSession db, IntegrationsAdmin admin, ICurrentUser user, IClock clock, SecretBox box,
    GitHubClient client, GitHubAppAuth auth) : ICommandHandler<SaveGlobalGitHubConnectionCommand, Guid>
{
    public const string App = "app";
    public const string Token = "token";

    public async ValueTask<Guid> Handle(SaveGlobalGitHubConnectionCommand c, CancellationToken ct)
    {
        await admin.RequireAsync(ct);
        var owner = GlobalIntegrations.OwnerId;
        var stored = c.Id is { } existing ? await db.GlobalGetAsync(existing, ct) ?? throw NotFound() : null;
        var kind = stored?.Kind ?? c.Kind.Trim().ToLowerInvariant();
        var name = c.Name.Trim();
        string? Kept(byte[]? sealedValue) => sealedValue is null || stored is null ? null : box.Open(sealedValue, stored.KeyVersion, owner);
        var pem = Given(c.PrivateKeyPem) ?? Kept(stored?.PrivateKey);
        var clientSecret = Given(c.ClientSecret) ?? Kept(stored?.ClientSecret);
        var token = Given(c.Token) ?? Kept(stored?.Token);
        var hook = Given(c.WebhookSecret) ?? Kept(stored?.WebhookSecret);
        var poll = c.PollMinutes != 0 ? c.PollMinutes : stored?.PollMinutes ?? GitHubAppOptions.DefaultPollMinutes;
        var appId = kind == App ? c.AppId.Trim() : null;
        var clientId = kind == App ? c.ClientId.Trim() : null;
        await ValidateAsync(c.Id, name, kind, appId, clientId, pem, clientSecret, token, hook, poll, ct);
        var login = kind != Token ? null : Given(c.Token) is null ? stored?.TokenLogin : await LoginAsync(token!, ct);
        var id = c.Id ?? Ids.New();
        var now = clock.UtcNow;
        var sealedKey = kind == App ? box.Seal(pem!, owner) : null;
        var sealedClient = kind == App && clientSecret is not null ? box.Seal(clientSecret, owner) : null;
        var sealedToken = kind == Token ? box.Seal(token!, owner) : null;
        var sealedHook = hook is null ? null : box.Seal(hook, owner);
        if (stored is null)
            await db.GlobalInsertAsync(id, name, kind, appId, clientId, sealedKey, sealedClient, sealedToken, login, sealedHook, poll, box.CurrentVersion,
                user.UserId, now, ct);
        else if (await db.GlobalUpdateAsync(id, name, appId, clientId, sealedKey, sealedClient, sealedToken, login, sealedHook, poll, box.CurrentVersion,
                     user.UserId, now, ct) is null)
            throw NotFound();
        auth.ForgetAll();
        return id;
    }

    private async Task ValidateAsync(Guid? id, string name, string kind, string? appId, string? clientId, string? pem, string? clientSecret, string? token,
        string? hook, int poll, CancellationToken ct)
    {
        Dictionary<string, string> errors = [];
        if (name.Length is 0 or > 100) errors["name"] = "1–100 characters";
        if (kind is not (App or Token)) errors["kind"] = "app or token";
        if (kind == App && (appId!.Length is 0 or > 40 || !appId.All(char.IsAsciiDigit))) errors["app_id"] = "The numeric App ID shown on the GitHub App page";
        if (kind == App && (clientId!.Length is 0 or > 100 || !clientId.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '.' or '_' or '-')))
            errors["client_id"] = "The Client ID shown on the GitHub App page (Iv1.… or Iv23…)";
        if (kind == App && !ValidKey(pem)) errors["private_key_pem"] = "A PEM RSA private key of the GitHub App";
        if (clientSecret?.Length > 256) errors["client_secret"] = "At most 256 characters";
        if (kind == Token && (token is null || !TokenShape(token))) errors["token"] = "A GitHub personal access token: ghp_… or github_pat_… (fine-grained)";
        if (hook is { Length: < 16 or > 256 }) errors["webhook_secret"] = "Empty (polling only) or 16 to 256 characters";
        if (poll is < 1 or > 60) errors["poll_minutes"] = "1 to 60 minutes";
        if (errors.Count == 0 && await db.GlobalNameTakenAsync(name, id ?? Guid.Empty, ct)) errors["name"] = "Another GitHub connection has this name";
        if (errors.Count > 0) throw new ValidationException(errors);
    }

    public static NotFoundException NotFound() => new("TASKS_GITHUB_CONNECTION_NOT_FOUND", "No such GitHub connection");

    private static string? Given(string value) => value.Trim() is { Length: > 0 } v ? v : null;

    private static bool TokenShape(string token) =>
        token.Length <= 255 && (token.StartsWith("ghp_", StringComparison.Ordinal) || token.StartsWith("github_pat_", StringComparison.Ordinal))
        && token.All(ch => char.IsAsciiLetterOrDigit(ch) || ch == '_');

    private static bool ValidKey(string? pem)
    {
        if (pem is null || pem.Length is 0 or > 16_384) return false;
        try
        {
            GitHubJwt.Validate(pem);
            return true;
        }
        catch (Exception e) when (e is CryptographicException or ArgumentException) { return false; }
    }

    private async Task<string> LoginAsync(string token, CancellationToken ct)
    {
        try { return await GitHubCall.RunAsync(() => client.UserLoginAsync(token, ct)); }
        catch (PreconditionException e) when (e.Reason == "TASKS_GITHUB_ACCESS")
        {
            throw new ValidationException(new Dictionary<string, string> { ["token"] = $"GitHub refused this token: {e.Message}" });
        }
    }
}
