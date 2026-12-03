namespace Copilot.Modules.Tasks.Reports.Persistence;

public sealed record TemplateRow(Guid Id, string Name, Guid? SourceFileId, string Css, int SectionCount, Guid? CreatedBy, DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
