using System.Text.Json;
using Copilot.Data;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Copilot.Modules.Tasks.Live;

public sealed class TaskNotifications(DataSources sources, TaskEventHub hub, ILogger<TaskNotifications> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ListenAsync(stoppingToken); }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                if (e is PostgresException { SqlState: PostgresErrorCodes.AdminShutdown }) log.LogDebug(e, "task notifications closed by the server, reconnecting");
                else log.LogWarning(e, "task notifications lost, reconnecting");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ListenAsync(CancellationToken ct)
    {
        await using var connection = await sources.Write.OpenConnectionAsync(ct);
        connection.Notification += (_, n) => Handle(n.Payload);
        await using (var listen = new NpgsqlCommand("LISTEN copilot_task_event", connection))
            await listen.ExecuteNonQueryAsync(ct);
        while (!ct.IsCancellationRequested) await connection.WaitAsync(ct);
    }

    private void Handle(string payload)
    {
        try
        {
            if (TaskEventJson.Read(payload) is { WorkspaceId.Length: > 0 } e) hub.Publish(e);
        }
        catch (JsonException e)
        {
            log.LogWarning(e, "task notification payload is not valid JSON");
        }
    }
}
