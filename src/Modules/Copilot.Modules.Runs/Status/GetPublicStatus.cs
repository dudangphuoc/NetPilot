using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Runs.Status;

/// <summary>Public status for the landing page: no sign-in, counts only, cached a minute. A database error reports
/// "not operational" instead of failing.</summary>
[Access(AccessKind.Anonymous)]
public sealed record GetPublicStatusQuery : IQuery<PublicStatus>;

/// <summary>Handles <see cref="GetPublicStatusQuery"/>.</summary>
public sealed class GetPublicStatusQueryHandler(IReadSession db, IClock clock, PublicStatusCache cache) : IQueryHandler<GetPublicStatusQuery, PublicStatus>
{
    public async ValueTask<PublicStatus> Handle(GetPublicStatusQuery q, CancellationToken ct)
    {
        var now = clock.UtcNow;
        if (cache.Last is { } last && now - last.CheckedAt < PublicStatusCache.Ttl) return last;
        var uptime = (long)(now - cache.StartedAt).TotalSeconds;
        try
        {
            var since = now.AddHours(-24);
            var stats = await db.PublicStatsAsync(since, ct) ?? new PublicStatsRow(0, 0, 0, 0, 0);
            var hours = await db.RunsByHourAsync(since, ct);
            var start = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, 0, 0, TimeSpan.Zero).AddHours(-23);
            var byHour = Enumerable.Range(0, 24).Select(h => hours.FirstOrDefault(x => x.Hour.ToUniversalTime() == start.AddHours(h))?.Runs ?? 0).ToList();
            return cache.Last = new PublicStatus(true, uptime, stats.Runs, stats.ToolCalls, stats.ActiveUsers, stats.McpSessions, stats.MedianRunMs, byHour, now);
        }
        catch (Npgsql.NpgsqlException)
        {
            return new PublicStatus(false, uptime, 0, 0, 0, 0, 0, [.. Enumerable.Repeat(0, 24)], now);
        }
    }
}
