namespace Copilot.Modules.Runs.Persistence;

/// <summary>Instance-wide counts of the last 24 hours (public status).</summary>
public sealed record PublicStatsRow(long Runs, long ToolCalls, long ActiveUsers, long McpSessions, long MedianRunMs);
