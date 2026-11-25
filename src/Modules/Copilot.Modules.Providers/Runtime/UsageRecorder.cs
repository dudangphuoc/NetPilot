using Copilot.Data;
using Copilot.Modules.Providers.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Providers.Runtime;

/// <summary>Adds one call to llm.usage for the connection whose key paid for it (owner = connection owner). Best
/// effort: a usage write never fails the model call.</summary>
public sealed class UsageRecorder(IServiceScopeFactory scopes, IClock clock, ILogger<UsageRecorder> log)
{
    public async Task RecordAsync(Guid connection, long inputTokens, long outputTokens, bool error)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
            var now = clock.UtcNow;
            var minute = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, TimeSpan.Zero);
            await db.RecordUsageAsync(minute, connection, error ? 1 : 0, inputTokens, outputTokens, CancellationToken.None);
        }
        catch (Exception e) when (e is Npgsql.NpgsqlException or InvalidOperationException)
        {
            log.LogWarning("usage not recorded for {Connection}: {Error}", connection, e.Message);
        }
    }
}
