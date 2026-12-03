namespace Copilot.Modules.Tasks.Templates;

public sealed record UserTemplateListRow(Guid Id, string Name, string SourceName, Guid SourceProjectId, DateTimeOffset CreatedAt, string[] Fields,
    string[] Views, int WorkflowCount)
{
    public ProjectTemplate Template => new(Id.ToString(), Name, SourceName, [.. Fields.Select(f => new TemplateField(f, "", []))],
        [.. Views.Select(v => new TemplateView(v, ""))], [.. Enumerable.Range(0, WorkflowCount).Select(_ => new TemplateWorkflow("", ""))],
        ProjectTemplates.UserKind);
}
