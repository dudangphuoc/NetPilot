namespace Copilot.Modules.Tasks.Templates;

public sealed record ProjectTemplate(string Id, string Name, string Description, TemplateField[] Fields, TemplateView[] Views, TemplateWorkflow[] Workflows,
    string Kind = ProjectTemplates.BuiltinKind);
