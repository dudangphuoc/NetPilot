namespace Copilot.Modules.Tasks.Persistence;

public sealed record InsightBurnupRow(DateOnly Day, int Scope, int Done);
