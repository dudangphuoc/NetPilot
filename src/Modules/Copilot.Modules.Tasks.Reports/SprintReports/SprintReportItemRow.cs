namespace Copilot.Modules.Tasks.Reports.SprintReports;

public sealed record SprintReportItemRow(Guid Id, string Key, string Title, string Status, string StatusCategory, string[] Labels, decimal? StoryPoints,
    int? EstimateSeconds, string Assignee, string ReleaseNote)
{
    public string? ReleaseVersion { get; init; }

    public string? ReleaseTitle { get; init; }

    public string? ReleaseStatus { get; init; }

    public DateTimeOffset? ReleaseAt { get; init; }
}
