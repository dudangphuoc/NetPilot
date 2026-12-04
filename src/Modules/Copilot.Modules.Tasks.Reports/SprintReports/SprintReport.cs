namespace Copilot.Modules.Tasks.Reports.SprintReports;

public sealed record SprintReport(SprintReportSprintRow? Sprint, List<SprintReportSprintRow> Sprints, List<SprintReportLine> Lines, List<SprintReportRisk> Risks,
    string NextSprint, DateTimeOffset GeneratedAt);
