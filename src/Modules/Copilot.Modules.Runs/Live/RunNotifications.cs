using Copilot.Data;
using Copilot.Modules.Runs.Recording;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Copilot.Modules.Runs.Live;

public sealed class RunNotifications(DataSources sources, RunExecutor executor, RunEventHub hub, ILogger<RunNotifications> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ListenAsync(stoppingToken); }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                if (e is PostgresException { SqlState: PostgresErrorCodes.AdminShutdown }) log.LogDebug(e, "run notifications closed by the server, reconnecting");
                else log.LogWarning(e, "run notifications lost, reconnecting");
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
