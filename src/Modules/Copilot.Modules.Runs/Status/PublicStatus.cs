namespace Copilot.Modules.Runs.Status;

public sealed record PublicStatus(bool Operational, long UptimeSeconds, long Runs, long ToolCalls, long ActiveUsers, long McpSessions, long MedianRunMs,
    IReadOnlyList<int> RunsByHour, DateTimeOffset CheckedAt);
