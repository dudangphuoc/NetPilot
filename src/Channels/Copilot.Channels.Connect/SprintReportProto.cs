using Copilot.Modules.Tasks.Reports.SprintReports;
using Google.Protobuf.WellKnownTypes;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public static class SprintReportProto
{
    public static V1.GetSprintReportResponse Report(SprintReport report)
    {
        var response = new V1.GetSprintReportResponse
        {
            Sprint = report.Sprint is { } s ? Sprint(s) : null, NextSprint = report.NextSprint, GeneratedAt = Timestamp.FromDateTimeOffset(report.GeneratedAt),
        };
        response.Sprints.AddRange(report.Sprints.Select(Sprint));
        response.Items.AddRange(report.Lines.Select(Item));
        response.Risks.AddRange(report.Risks.Select(r => new V1.SprintReportRisk { Code = r.Code, ItemKeys = { r.ItemKeys } }));
        return response;
    }

    public static V1.ReportTemplate Template(ReportTemplateRow t) => new()
    {
        Id = t.Id.ToString(), Kind = t.Kind, Name = t.Name, ConfigJson = t.Config, CreatedAt = Timestamp.FromDateTimeOffset(t.CreatedAt),
        UpdatedAt = Timestamp.FromDateTimeOffset(t.UpdatedAt),
    };

    private static V1.SprintReportSprint Sprint(SprintReportSprintRow s) => new()
    {
        Id = s.Id.ToString(), Name = s.Name, StartsOn = SprintReportJson.Day(s.StartsOn), EndsOn = SprintReportJson.Day(s.EndsOn), State = s.State, Goal = s.Goal,
    };

    private static V1.SprintReportItem Item(SprintReportLine l) => new()
    {
        Id = l.Item.Id.ToString(), Key = l.Item.Key, Title = l.Item.Title, Status = l.Item.Status, StatusCategory = l.Item.StatusCategory,
        Assignee = l.Item.Assignee, Labels = { l.Item.Labels }, HasStoryPoints = l.Item.StoryPoints is not null, StoryPoints = (double)(l.Item.StoryPoints ?? 0),
        Hours = Math.Round((l.Item.EstimateSeconds ?? 0) / 3600.0, 2), Progress = l.Progress, Released = l.Released, Reason = l.Reason,
        ReleaseNote = l.Item.ReleaseNote, ReleaseVersion = l.Item.ReleaseVersion ?? "", ReleaseTitle = l.Item.ReleaseTitle ?? "",
        ReleaseAt = l.Item.ReleaseAt is { } at ? Timestamp.FromDateTimeOffset(at) : null,
    };
}
