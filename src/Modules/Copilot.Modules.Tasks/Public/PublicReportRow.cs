namespace Copilot.Modules.Tasks.Public;

public sealed record PublicReportRow(string LayoutKey, DateOnly PeriodStart, DateOnly PeriodEnd, string Data, string ProjectName);
