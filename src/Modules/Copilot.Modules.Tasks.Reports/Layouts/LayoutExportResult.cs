namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed record LayoutExportResult(Guid FileId, string FileName, string ContentType, string[] Warnings);
