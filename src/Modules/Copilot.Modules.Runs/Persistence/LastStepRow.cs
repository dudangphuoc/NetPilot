namespace Copilot.Modules.Runs.Persistence;

public sealed record LastStepRow(long InputTokens, long OutputTokens, string Model);
