using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Webhooks;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.GitHub.Sync;

public sealed class GitHubWorkerSteps(IServiceScopeFactory scopes, IClock clock, GitHubAppOptions options, ILogger<GitHubWorkerSteps> log)
{
    public async Task<bool> SyncNextRepoAsync(CancellationToken ct)
    {
        var lease = Ids.New();
        var started = clock.UtcNow;
        var claim = await WriteAsync(db => db.ClaimRepoSyncAsync(started, lease, ct));
        if (claim is null) return false;
        try { await SendAsync(new SyncTaskGitHubRepoCommand(claim.WorkspaceId, claim.Id, lease, started), ct); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "tasks github sync of repo {Repo} failed", claim.Id);
            var error = Describe(e);
            await WriteAsync(async db =>
            {
                await db.InsertSyncRunAsync(Ids.New(), claim.WorkspaceId, claim.Id, "failed", 0, error, started, clock.UtcNow, CancellationToken.None);
                await db.TrimSyncRunsAsync(claim.WorkspaceId, claim.Id, CancellationToken.None);
                await db.ReleaseRepoSyncAsync(claim.WorkspaceId, claim.Id, lease, clock.UtcNow, options.PollMinutes, CancellationToken.None);
                return true;
            });
        }
        return true;
    }

    public async Task<bool> ApplyNextDeliveryAsync(CancellationToken ct)
    {
        var lease = Ids.New();
        var delivery = await WriteAsync(db => db.ClaimDeliveryAsync(clock.UtcNow, lease, ct));
        if (delivery is null) return false;
        try { await SendAsync(new ApplyGitHubDeliveryCommand(delivery.Id, lease, delivery.Event, delivery.Payload, delivery.WorkspaceId, delivery.GlobalConnectionId), ct); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "tasks github delivery {Delivery} failed (attempt {Attempt})", delivery.Id, delivery.Attempts);
            var error = Describe(e);
            await WriteAsync(async db =>
            {
                await db.FailDeliveryAsync(delivery.Id, lease, error, clock.UtcNow.AddMinutes(delivery.Attempts), CancellationToken.None);
                return true;
            });
        }
        return true;
    }

    public Task PurgeAsync(CancellationToken ct) => WriteAsync(async db =>
    {
        await db.PurgeDeliveriesAsync(clock.UtcNow.AddDays(-7), ct);
        return true;
    });

    private async Task SendAsync<T>(ICommand<T> command, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentUser>().AsSystem();
        await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, ct);
    }

    private async Task<T> WriteAsync<T>(Func<IWriteSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IWriteSession>());
    }

    private static string Describe(Exception e)
    {
        var text = e is AppException app ? $"{app.Reason}: {app.Message}" : e.Message;
        return text.Length > 1000 ? text[..1000] : text;
    }
}
