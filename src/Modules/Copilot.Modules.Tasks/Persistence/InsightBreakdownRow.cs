namespace Copilot.Modules.Tasks.Persistence;

public sealed record InsightBreakdownRow(string Key, string Label, int Total, int Todo, int InProgress, int Done);
