namespace Copilot.Modules.Tasks.Reports.SprintReports;

public sealed record SprintReportLine(SprintReportItemRow Item, bool Released, int Progress, string Reason);
