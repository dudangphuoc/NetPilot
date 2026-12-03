using Copilot.Cqrs;
using Copilot.Modules.Tasks.Bot;

namespace Copilot.Modules.Tasks.Reports.Projects;

public sealed class BotSprintReportStep : IBotJobStep
{
    public string Kind => BotKinds.SprintReport;

    public async Task<string> RunAsync(IMediator mediator, BotStepInput input, CancellationToken ct)
    {
        var template = input.Id("template_id") ?? throw new ValidationException(new Dictionary<string, string>
        {
            ["settings_json"] = "sprint_report needs template_id (a report template) in the job settings",
        });
        var file = await mediator.Send(new ExportTaskProjectReportCommand(input.ProjectId, "sprint", input.Id("iteration_id"), null, template, []), ct);
        return $"Sprint report exported: {file.FileName} (file id {file.FileId})";
    }
}
