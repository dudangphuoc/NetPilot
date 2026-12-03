namespace Copilot.Modules.Tasks.Persistence;

public sealed record InsightIterationRow(Guid Id, string Name, DateOnly StartsOn, DateOnly EndsOn, string State, int Total, int Todo, int InProgress, int Done);
