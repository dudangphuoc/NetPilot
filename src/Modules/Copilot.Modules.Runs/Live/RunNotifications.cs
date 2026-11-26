using Copilot.Data;
using Copilot.Modules.Runs.Recording;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Copilot.Modules.Runs.Live;

/// <summary>FIX-13: one LISTEN connection per node. copilot_run_cancel stops a run executed here; copilot_run_event
/// wakes followers and run-list watchers. Reconnects after a failure; polling covers the gap.</summary>
public sealed class RunNotifications(DataSources sources, RunExecutor executor, RunEventHub hub, ILogger<RunNotifications> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ListenAsync(stoppingToken); }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.LogWarning(e, "run notifications lost, reconnecting");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ListenAsync(CancellationToken ct)
    {
        await using var connection = await sources.Write.OpenConnectionAsync(ct);
        connection.Notification += (_, n) => Handle(n.Channel, n.Payload);
        await using (var listen = new NpgsqlCommand("LISTEN copilot_run_cancel; LISTEN copilot_run_event", connection))
            await listen.ExecuteNonQueryAsync(ct);
        while (!ct.IsCancellationRequested) await connection.WaitAsync(ct);
    }

    private void Handle(string channel, string runId)
    {
        if (channel == "copilot_run_cancel") executor.Cancel(runId);
        else hub.Nudge(runId);
    }
}
