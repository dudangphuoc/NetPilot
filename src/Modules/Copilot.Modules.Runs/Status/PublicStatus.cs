namespace Copilot.Modules.Runs.Status;

/// <summary>What the landing page shows about the instance (aggregates of the last 24 hours).</summary>
public sealed record PublicStatus(bool Operational, long UptimeSeconds, long Runs, long ToolCalls, long ActiveUsers, long McpSessions, long MedianRunMs,
    IReadOnlyList<int> RunsByHour, DateTimeOffset CheckedAt);
