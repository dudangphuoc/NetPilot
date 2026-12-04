namespace Copilot.Modules.Tasks.Reports.SprintReports;

public sealed record SprintReportSprintRow(Guid Id, string Name, DateOnly StartsOn, DateOnly EndsOn, string State, string Goal);
