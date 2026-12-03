namespace Copilot.Modules.Tasks.Insights;

public sealed record InsightGroup(string Kind, Guid? FieldId)
{
    public const string Status = "status";
    public const string Option = "option";
    public const string Iteration = "iteration";
    public const string Assignee = "assignee";
}
