namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed class LayoutComposer(LayoutData data, LayoutRenderer renderer, ILayoutSummaryWriter summaries)
{
    public async Task<LayoutComposed> ComposeAsync(LayoutOwner owner, LayoutBody body, LayoutPeriod period, bool preview, string title, string language,
        CancellationToken ct)
    {
        var labels = LayoutLabels.For(language);
        var set = await data.BuildAsync(owner, period, ct);
        var summary = HasSummary(body) ? await summaries.WriteAsync(set, labels, ct) : "";
        var rendered = renderer.Render(body, set, summary, preview, title, labels);
        if (set.Notes.Count > 0) rendered = rendered with { Warnings = [.. rendered.Warnings.Concat(set.Notes).Distinct()] };
        return new LayoutComposed(rendered, set);
    }

    private static bool HasSummary(LayoutBody b) =>
        (b.Blocks ?? []).Concat(b.Page?.Header ?? []).Concat(b.Page?.Footer ?? []).Any(x => x.Type == "summary");
}
