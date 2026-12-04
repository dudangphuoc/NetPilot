namespace Copilot.Modules.Tasks.Reports.Layouts;

public interface ILayoutSummaryWriter
{
    Task<string> WriteAsync(LayoutDataSet data, LayoutLabels labels, CancellationToken ct);
}
