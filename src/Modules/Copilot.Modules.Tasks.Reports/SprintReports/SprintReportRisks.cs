namespace Copilot.Modules.Tasks.Reports.SprintReports;

public static class SprintReportRisks
{
    public static List<SprintReportRisk> Find(List<SprintReportLine> lines, SprintReportSprintRow sprint, DateOnly today)
    {
        var risks = new List<SprintReportRisk>();
        Add(risks, "blocked", lines.Where(l => l.Reason == SprintReleaseReasons.Blocked));
        Add(risks, "failed_qa", lines.Where(l => l.Reason == SprintReleaseReasons.FailedQa));
        Add(risks, "unestimated", lines.Where(l => l.Item.StatusCategory != "done" && l.Item.StoryPoints is null && l.Item.EstimateSeconds is null));
        Add(risks, "unassigned", lines.Where(l => l.Item.StatusCategory != "done" && l.Item.Assignee.Length == 0));
        var open = lines.Where(l => l.Item.StatusCategory != "done").ToList();
        var ending = sprint.State != "closed" && today <= sprint.EndsOn && sprint.EndsOn.DayNumber - today.DayNumber <= 2;
        if (ending && lines.Count > 0 && open.Count * 2 > lines.Count) Add(risks, "behind_schedule", open);
        return risks;
    }

    private static void Add(List<SprintReportRisk> risks, string code, IEnumerable<SprintReportLine> lines)
    {
        var keys = lines.Select(l => l.Item.Key).ToArray();
        if (keys.Length > 0) risks.Add(new SprintReportRisk(code, keys));
    }
}
