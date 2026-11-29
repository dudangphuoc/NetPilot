namespace Copilot.Modules.Runs.Persistence;

public sealed record UsageRow(DateTimeOffset Day, string Agent, Guid? UserId, int Runs, int Failed, long InputTokens, long OutputTokens, long CostMicros);
