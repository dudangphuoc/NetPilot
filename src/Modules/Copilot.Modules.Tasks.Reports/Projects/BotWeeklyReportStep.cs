using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Bot;
using Copilot.Modules.Tasks.Reports.Layouts;

namespace Copilot.Modules.Tasks.Reports.Projects;

public sealed class BotWeeklyReportStep : IBotJobStep
{
    public string Kind => BotKinds.WeeklyReport;

    public async Task<string> RunAsync(IMediator mediator, BotStepInput input, CancellationToken ct)
    {
        var key = input.Text("layout_key") ?? (await mediator.Query(new ListReportLayoutsQuery(input.ProjectId, false), ct)).FirstOrDefault()?.LayoutKey
            ?? throw new ValidationException(new Dictionary<string, string>
            {
                ["settings_json"] = "weekly_report needs a report layout in the project, or layout_key in the job settings",
            });
        var days = input.Settings["period_days"] is JsonValue v && v.TryGetValue<int>(out var n) ? n : 7;
        var file = await mediator.Send(new ExportReportLayoutPdfCommand(input.ProjectId, key, null, days, true), ct);
        return $"Weekly report exported with a snapshot: {file.FileName} (file id {file.FileId})";
    }
}
