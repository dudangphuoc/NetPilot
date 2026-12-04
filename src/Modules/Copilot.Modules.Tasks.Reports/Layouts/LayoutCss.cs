namespace Copilot.Modules.Tasks.Reports.Layouts;

public static class LayoutCss
{
    public static string Build(LayoutPage page)
    {
        var numbers = (page.PageNumbers ?? "page_x_of_y") switch
        {
            "none" => "",
            "page_x" => "@bottom-right { content: \"Page \" counter(page); }",
            _ => "@bottom-right { content: \"Page \" counter(page) \" of \" counter(pages); }",
        };
        var accent = page.Accent ?? "#1f2937";
        return $$"""
            @page { size: {{page.Size ?? "A4"}} {{page.Orientation ?? "portrait"}}; margin: {{page.MarginMm ?? 16}}mm;
              @top-center { content: element(layoutHeader); } @bottom-center { content: element(layoutFooter); } {{numbers}} }
            .layout-header { position: running(layoutHeader); font-size: 8.5pt; color: #6b7280; }
            .layout-footer { position: running(layoutFooter); font-size: 8.5pt; color: #6b7280; }
            body { font-family: "DejaVu Sans", Arial, sans-serif; font-size: 10pt; color: #111827; counter-reset: sec; }
            h1, h2, h3, h4 { color: {{accent}}; margin: 14pt 0 6pt; }
            h1 { font-size: 20pt; } h2 { font-size: 14pt; } h3 { font-size: 12pt; } h4 { font-size: 11pt; }
            .num { counter-increment: sec; } .num::before { content: counter(sec) ". "; }
            .kicker { text-transform: uppercase; letter-spacing: .08em; font-size: 8.5pt; color: #6b7280; margin: 0; }
            .callout, .banner { border-left: 4pt solid #9ca3af; background: #f3f4f6; padding: 6pt 10pt; margin: 8pt 0; }
            .tone-info .callout, .tone-info .banner { border-color: #2563eb; background: #eff6ff; }
            .tone-warning .callout, .tone-warning .banner { border-color: #d97706; background: #fffbeb; }
            .tone-warning .callout { border: 1pt solid #d97706; border-left-width: 4pt; }
            .tone-danger .callout, .tone-danger .banner { border-color: #dc2626; background: #fef2f2; }
            .stat { font-weight: bold; } .summary { font-style: italic; } .empty { color: #6b7280; font-style: italic; }
            table { width: 100%; border-collapse: collapse; margin: 6pt 0; }
            th { background: #1f2937; color: #ffffff; text-align: left; }
            th, td { border: 0.5pt solid #d1d5db; padding: 4pt 6pt; vertical-align: top; }
            img { max-width: 100%; } .page-break { break-after: page; }
            """;
    }
}
