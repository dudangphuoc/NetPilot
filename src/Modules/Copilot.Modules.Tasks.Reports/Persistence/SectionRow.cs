namespace Copilot.Modules.Tasks.Reports.Persistence;

public sealed record SectionRow(Guid Id, Guid TemplateId, string SectionKey, int Version, int Position, string Kind, string Title, string Html, Guid? CreatedBy,
    DateTimeOffset CreatedAt);
