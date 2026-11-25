using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Runs.Recording;

/// <summary>Startup sweep (20/01 §3): a 'running' run whose heartbeat is older than <see cref="StaleAfter"/> lost its
/// process → 'interrupted', resumable from its last checkpoint with ResumeRun.</summary>
public sealed class RunsMaintenance(IServiceScopeFactory scopes, IRunStore store, IClock clock)
{
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(2);

    public async Task<int> MarkInterruptedAsync(CancellationToken ct)
    {
        List<StaleRunRow> stale;
        await using (var scope = scopes.CreateAsyncScope())
            stale = await scope.ServiceProvider.GetRequiredService<IReadSession>().StaleRunningAsync(clock.UtcNow - StaleAfter, ct);
        foreach (var row in stale)
        {
            if (await store.LoadAsync(row.Id, ct) is not { Status: RunStatus.Running } run) continue;
            run.Status = RunStatus.Interrupted;
            await store.SaveAsync(run, ct);
        }
        return stale.Count;
    }
}
