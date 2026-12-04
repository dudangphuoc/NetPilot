namespace Copilot.Modules.Tasks.Templates;

public sealed record UserTemplateRow(Guid Id, string Name, Guid SourceProjectId, DateTimeOffset CreatedAt);
