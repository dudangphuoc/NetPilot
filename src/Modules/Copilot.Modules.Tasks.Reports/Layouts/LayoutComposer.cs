namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed class LayoutComposer(LayoutData data, LayoutRenderer renderer, ILayoutSummaryWriter summaries)
{
    public async Task<LayoutComposed> ComposeAsync(LayoutOwner owner, LayoutBody body, LayoutPeriod period, bool preview, string title, CancellationToken ct)
    {
        var set = await data.BuildAsync(owner, period, ct);
        var summary = HasSummary(body) ? await summaries.WriteAsync(set, ct) : "";
        var rendered = renderer.Render(body, set, summary, preview, title);
        if (set.Notes.Count > 0) rendered = rendered with { Warnings = [.. rendered.Warnings.Concat(set.Notes).Distinct()] };
        return new LayoutComposed(rendered, set);
    }

    private static bool HasSummary(LayoutBody b) =>
        (b.Blocks ?? []).Concat(b.Page?.Header ?? []).Concat(b.Page?.Footer ?? []).Any(x => x.Type == "summary");
}
