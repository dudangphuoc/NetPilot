namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed class LayoutComposer(LayoutData data, LayoutRenderer renderer, ILayoutSummaryWriter summaries)
{
    public async Task<LayoutComposed> ComposeAsync(LayoutOwner owner, LayoutBody body, LayoutPeriod period, bool preview, string title, CancellationToken ct)
    {
        var set = await data.BuildAsync(owner, period, ct);
        var summary = HasSummary(body) ? await summaries.WriteAsync(set, ct) : "";
        return new LayoutComposed(renderer.Render(body, set, summary, preview, title), set);
    }

    private static bool HasSummary(LayoutBody b) =>
        (b.Blocks ?? []).Concat(b.Page?.Header ?? []).Concat(b.Page?.Footer ?? []).Any(x => x.Type == "summary");
}
