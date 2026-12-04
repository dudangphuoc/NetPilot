using System.Security.Cryptography;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Jira.Global;

public sealed class JiraIntegrationsMigrator(IServiceScopeFactory scopes, SecretBox box, IClock clock, ILogger<JiraIntegrationsMigrator> log) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        try { log.LogInformation("jira integrations migrator: {Moved} connections moved to global connections", await RunAsync(ct)); }
        catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "jira integrations migrator failed; it runs again on the next start"); }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    public async Task<int> RunAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        await db.BeginAsync(ct);
        try
        {
            var moved = 0;
            foreach (var c in await db.LegacyConnectionsAsync(ct))
            {
                var global = await db.GlobalByCredentialAsync(c.BaseUrl, c.AuthEmail, ct) ?? await CreateAsync(db, c, ct);
                await db.AssignGlobalAsync(c.Id, global, ct);
                moved++;
            }
            await db.CommitAsync(ct);
            return moved;
        }
        catch
        {
            await db.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<Guid> CreateAsync(IWriteSession db, JiraLegacyConnectionRow c, CancellationToken ct)
    {
        var id = Ids.New();
        var owner = GlobalIntegrations.OwnerId;
        var token = box.Open(c.Secret, c.KeyVersion, c.Id);
        var hook = c is { WebhookSecret: { } w, WebhookKeyVersion: { } v } ? box.Open(w, v, c.Id) : RandomNumberGenerator.GetHexString(48, lowercase: true);
        var name = c.Name;
        for (var n = 2; await db.GlobalNameTakenAsync(name, id, ct); n++) name = $"{c.Name[..Math.Min(c.Name.Length, 90)]} ({n})";
        await db.GlobalInsertAsync(id, name, c.BaseUrl, c.AuthEmail, box.Seal(token, owner), box.Seal(hook, owner), c.WebhookSecret is not null,
            c.WebhookSecret is not null ? JiraSchedule.WebhookPollMinutes : JiraSchedule.DefaultPollMinutes, box.CurrentVersion, c.CreatedBy, clock.UtcNow, ct);
        return id;
    }
}
