using System.Globalization;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed class StaticSummaryWriter : ILayoutSummaryWriter
{
    public Task<string> WriteAsync(LayoutDataSet data, CancellationToken ct)
    {
        var c = data.Counts();
        var delivered = data.Rows(new LayoutBinding("delivered"), []).Count;
        return Task.FromResult(string.Create(CultureInfo.InvariantCulture,
            $"{c["on_track"]} on track, {c["at_risk"]} at risk, {c["late"]} late, {c["needs_update"]} need an update; {delivered} delivered and {c["decisions"]} decisions needed this period."));
    }
}
