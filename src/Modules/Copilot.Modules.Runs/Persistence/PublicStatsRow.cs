namespace Copilot.Modules.Runs.Persistence;

public sealed record PublicStatsRow(long Runs, long ToolCalls, long ActiveUsers, long McpSessions, long MedianRunMs);
