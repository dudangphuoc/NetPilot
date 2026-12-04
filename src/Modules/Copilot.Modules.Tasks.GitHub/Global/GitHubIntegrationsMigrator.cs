using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.GitHub.Global;

public sealed class GitHubIntegrationsMigrator(IServiceScopeFactory scopes, SecretBox box, IClock clock, ILogger<GitHubIntegrationsMigrator> log) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        try
        {
            var (workspaces, tokens) = await RunAsync(ct);
            log.LogInformation("github integrations migrator: {Workspaces} workspaces bound to global connections, {Tokens} sign-ins moved", workspaces, tokens);
        }
        catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "github integrations migrator failed; it runs again on the next start"); }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    public async Task<(int Workspaces, int Tokens)> RunAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        await db.BeginAsync(ct);
        try
        {
            var (workspaces, tokens) = (0, 0);
            var owner = GlobalIntegrations.OwnerId;
            var now = clock.UtcNow;
            foreach (var t in await db.MigrateLegacyTokensAsync(ct))
            {
                var global = await db.MigrateGlobalByLoginAsync(t.TokenLogin, ct) ?? await InsertAsync(db, "GitHub " + t.TokenLogin, "token", null, null, null, null,
                    box.Seal(box.Open(t.Token, t.KeyVersion, t.WorkspaceId), owner), t.TokenLogin,
                    box.Seal(box.Open(t.WebhookSecret, t.KeyVersion, t.WorkspaceId), owner), t.UpdatedBy, ct);
                await db.MigrateBindAsync(t.WorkspaceId, global, now, ct);
                workspaces++;
            }
            foreach (var a in await db.MigrateLegacyAppsAsync(ct))
            {
                var global = await db.MigrateGlobalByAppAsync(a.AppId, ct) ?? await InsertAsync(db, "GitHub App " + a.AppId, "app", a.AppId, a.ClientId,
                    box.Seal(box.Open(a.PrivateKey, a.KeyVersion, a.WorkspaceId), owner),
                    a.ClientSecret is { } cs ? box.Seal(box.Open(cs, a.KeyVersion, a.WorkspaceId), owner) : null, null, null,
                    box.Seal(box.Open(a.WebhookSecret, a.KeyVersion, a.WorkspaceId), owner), a.UpdatedBy, ct);
                await db.MigrateBindAsync(a.WorkspaceId, global, now, ct);
                await db.MigrateInstallationsAsync(a.WorkspaceId, global, ct);
                tokens += await db.MigrateUserTokensAsync(a.WorkspaceId, global, ct);
                workspaces++;
            }
            await db.CommitAsync(ct);
            return (workspaces, tokens);
        }
        catch
        {
            await db.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<Guid> InsertAsync(IWriteSession db, string baseName, string kind, string? appId, string? clientId, byte[]? key, byte[]? clientSecret,
        byte[]? token, string? login, byte[] hook, Guid? by, CancellationToken ct)
    {
        var id = Ids.New();
        var name = baseName;
        for (var n = 2; await db.GlobalNameTakenAsync(name, id, ct); n++) name = $"{baseName} ({n})";
        await db.GlobalInsertAsync(id, name, kind, appId, clientId, key, clientSecret, token, login, hook, GitHubAppOptions.DefaultPollMinutes, box.CurrentVersion, by,
            clock.UtcNow, ct);
        return id;
    }
}
