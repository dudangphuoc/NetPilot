namespace Copilot.Modules.Tasks.Reports.SprintReports;

public static class SprintReleaseReasons
{
    public const string Blocked = "blocked";
    public const string InReview = "in_review";
    public const string FailedQa = "failed_qa";
    public const string CarriedOver = "carried_over";
    public const string NoRelease = "no_release";
    public const string ReleaseDraft = "release_draft";
    public const string ReleasedLater = "released_later";
    public const string InProgress = "in_progress";
    public const string NotStarted = "not_started";

    private static readonly string[] BlockedLabels = ["blocked", "blocker", "on-hold", "on_hold"];
    private static readonly string[] FailedLabels = ["failed-qa", "qa-failed", "failed_qa", "qa_failed", "reopened"];

    public static bool Released(SprintReportItemRow item, SprintReportSprintRow sprint) =>
        item.ReleaseStatus == "published" && item.ReleaseAt is { } at && DateOnly.FromDateTime(at.UtcDateTime) <= sprint.EndsOn;

    public static string Reason(SprintReportItemRow item, SprintReportSprintRow sprint, DateOnly today)
    {
        if (Released(item, sprint)) return "";
        if (Has(item, BlockedLabels) || Contains(item.Status, "block")) return Blocked;
        if (Has(item, FailedLabels) || Contains(item.Status, "fail")) return FailedQa;
        if (item.StatusCategory == "done") return DoneReason(item);
        if (Contains(item.Status, "review") || Contains(item.Status, "qa") || Contains(item.Status, "test")) return InReview;
        if (sprint.State == "closed" || today > sprint.EndsOn) return CarriedOver;
        return item.StatusCategory == "in_progress" ? InProgress : NotStarted;
    }

    public static int Progress(SprintReportItemRow item, bool released) => released || item.StatusCategory == "done" ? 100 : item.StatusCategory switch
    {
        "in_progress" when Contains(item.Status, "review") || Contains(item.Status, "qa") || Contains(item.Status, "test") => 75,
        "in_progress" => 50,
        _ => 0,
    };

    private static string DoneReason(SprintReportItemRow item) => item.ReleaseStatus switch
    {
        "published" => ReleasedLater,
        "draft" => ReleaseDraft,
        _ => NoRelease,
    };

    private static bool Has(SprintReportItemRow item, string[] wanted) => item.Labels.Any(l => wanted.Contains(l.Trim().ToLowerInvariant()));

    private static bool Contains(string status, string part) => status.Contains(part, StringComparison.OrdinalIgnoreCase);
}
