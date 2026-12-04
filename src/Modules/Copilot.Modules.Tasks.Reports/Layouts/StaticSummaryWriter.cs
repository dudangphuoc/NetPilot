namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed class StaticSummaryWriter : ILayoutSummaryWriter
{
    public Task<string> WriteAsync(LayoutDataSet data, LayoutLabels labels, CancellationToken ct)
    {
        var c = data.Counts();
        var delivered = data.Rows(new LayoutBinding("delivered"), []).Count;
        return Task.FromResult(labels.Summary(c["on_track"], c["at_risk"], c["late"], c["needs_update"], delivered, c["decisions"]));
    }
}
