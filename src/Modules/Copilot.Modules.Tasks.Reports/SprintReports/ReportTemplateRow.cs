namespace Copilot.Modules.Tasks.Reports.SprintReports;

public sealed record ReportTemplateRow(Guid Id, string Kind, string Name, string Config, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
