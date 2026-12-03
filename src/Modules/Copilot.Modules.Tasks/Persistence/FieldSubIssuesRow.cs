namespace Copilot.Modules.Tasks.Persistence;

public sealed record FieldSubIssuesRow(Guid ItemId, Guid? ParentId, int Done, int Total);
