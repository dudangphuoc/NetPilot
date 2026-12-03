using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;

namespace Copilot.Modules.Tasks.Reports.Projects;

[Access(AccessKind.Authenticated)]
public sealed record ExportTaskProjectReportCommand(Guid ProjectId, string Kind, Guid? IterationId, Guid? ViewId, Guid TemplateId, string[] Labels)
    : ICommand<TaskExportResult>;

public sealed class ExportTaskProjectReportCommandHandler(ProjectAccess access, ProjectReportData data, ProjectReportExporter exporter)
    : ICommandHandler<ExportTaskProjectReportCommand, TaskExportResult>
{
    public async ValueTask<TaskExportResult> Handle(ExportTaskProjectReportCommand c, CancellationToken ct)
    {
        var kind = ProjectReportKinds.Require(c.Kind);
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Read, ct);
        var report = await data.BuildAsync(project, kind, c.IterationId, c.ViewId, c.Labels, ct);
        return await exporter.ExportAsync(project, kind, c.TemplateId, report, ct);
    }
}
