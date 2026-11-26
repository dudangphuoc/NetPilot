namespace Copilot.Modules.Runs.Persistence;

/// <summary>Totals of one thread run and its last model call (tokens, model, request characters by part).</summary>
public sealed record RunStatRow(string RunId, string Status, long InputTokens, long OutputTokens, int Calls, long DurationMs, int ToolCalls, string Model,
    long LastInputTokens, long LastOutputTokens, long SystemChars, long SummaryChars, long ToolChars, long MessageChars, DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt, long CostMicros);
