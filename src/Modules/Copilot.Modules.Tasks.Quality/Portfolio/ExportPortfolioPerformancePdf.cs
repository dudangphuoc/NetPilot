using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;

namespace Copilot.Modules.Tasks.Quality.Portfolio;

[Access(AccessKind.Authenticated)]
public sealed record ExportPortfolioPerformancePdfCommand(PortfolioPerformanceFilter Filter) : ICommand<TaskExportResult>;

public sealed class ExportPortfolioPerformancePdfCommandHandler(PortfolioPerformanceReader reader, ITaskDocumentExporter exporter)
    : ICommandHandler<ExportPortfolioPerformancePdfCommand, TaskExportResult>
{
    public async ValueTask<TaskExportResult> Handle(ExportPortfolioPerformancePdfCommand c, CancellationToken ct)
    {
        var data = await reader.ReadAsync(c.Filter, ct);
        if (data.WorkspaceId is not { } workspace) throw new NotFoundException("TASKS_PORTFOLIO_EMPTY", "No project to report on");
        return await exporter.ExportPdfAsync(new TaskDocument(workspace, PortfolioPerformanceHtml.Title, PortfolioPerformanceHtml.Render(data),
            PortfolioPerformanceHtml.Css), ct);
    }
}
