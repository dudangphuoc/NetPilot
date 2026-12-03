using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Bot;

public static class BotKinds
{
    public const string DailyDigest = "daily_digest";
    public const string Triage = "triage";
    public const string PrReview = "pr_review";
    public const string ReleaseDraft = "release_draft";
    public const string SprintReport = "sprint_report";
    public const string WeeklyReport = "weekly_report";

    public static readonly string[] All = [DailyDigest, Triage, PrReview, ReleaseDraft, SprintReport, WeeklyReport];

    public static string Require(string? kind) =>
        All.FirstOrDefault(k => k == kind?.Trim().ToLowerInvariant())
        ?? throw new ValidationException(new Dictionary<string, string> { ["kind"] = $"One of {string.Join(", ", All)}" });
}
