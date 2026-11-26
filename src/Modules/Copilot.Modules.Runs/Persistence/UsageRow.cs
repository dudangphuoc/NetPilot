namespace Copilot.Modules.Runs.Persistence;

/// <summary>Runs, tokens and cost (micro-USD) of one agent and user on one day.</summary>
public sealed record UsageRow(DateTimeOffset Day, string Agent, Guid? UserId, int Runs, int Failed, long InputTokens, long OutputTokens, long CostMicros);
