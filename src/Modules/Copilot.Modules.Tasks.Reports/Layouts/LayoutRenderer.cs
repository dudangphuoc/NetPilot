using System.Text;
using Copilot.Modules.Tasks.Reports.Rendering;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed class LayoutRenderer
{
    private const string PreviewScript = "<script>document.addEventListener(\"click\",function(e){var i=e.target.closest(\"[data-item-id]\");"
        + "if(i){parent.postMessage({itemId:i.getAttribute(\"data-item-id\"),projectId:i.getAttribute(\"data-project-id\")||\"\"},\"*\");return;}"
        + "var s=e.target.closest(\"[data-block-id]\");if(s){parent.postMessage({blockId:s.getAttribute(\"data-block-id\")},\"*\");}});</script>";

    public LayoutRendered Render(LayoutBody body, LayoutDataSet data, string summary, bool preview, string title)
    {
        var warnings = new List<string>();
        var page = body.Page ?? new LayoutPage();
        var sb = new StringBuilder("<!doctype html><html><head><meta charset=\"utf-8\"><title>").Append(HtmlText.Escape(title)).Append("</title></head><body>");
        Running(sb, "layout-header", page.Header, data, summary, warnings);
        Running(sb, "layout-footer", page.Footer, data, summary, warnings);
        foreach (var b in body.Blocks ?? []) LayoutBlockWriter.Write(sb, b, data, summary, warnings);
        if (preview) sb.Append(PreviewScript);
        sb.Append("</body></html>");
        return new LayoutRendered(sb.ToString(), LayoutCss.Build(page), [.. warnings.Distinct()]);
    }

    private static void Running(StringBuilder sb, string css, List<LayoutBlock>? blocks, LayoutDataSet data, string summary, List<string> warnings)
    {
        if (blocks is not { Count: > 0 }) return;
        sb.Append("<div class=\"").Append(css).Append("\">");
        foreach (var b in blocks) LayoutBlockWriter.Write(sb, b, data, summary, warnings);
        sb.Append("</div>");
    }
}
