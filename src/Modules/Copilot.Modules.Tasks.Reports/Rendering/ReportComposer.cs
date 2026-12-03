using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Reports.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.Rendering;

public sealed class ReportComposer(ITemplateRenderer renderer, IClock clock)
{
    private const string PageCss = ".copilot-header { position: running(copilotHeader); } .copilot-footer { position: running(copilotFooter); } "
        + "@page { @top-center { content: element(copilotHeader); } @bottom-center { content: element(copilotFooter); } } "
        + ".copilot-signature { page-break-inside: avoid; margin-top: 24pt; } ";

    public void RequireValid(string html, string field) => Render(html, new JsonObject(), field);

    public async Task<ReportSource> LoadAsync(IReadSession db, Guid workspaceId, Guid templateId, IReadOnlyList<Guid> itemIds, CancellationToken ct)
    {
        var template = await db.GetTemplateAsync(workspaceId, templateId, ct)
            ?? throw new NotFoundException("TASKS_REPORTS_TEMPLATE_NOT_FOUND", "No such report template");
        var sections = await db.ListLatestSectionsAsync(workspaceId, templateId, ct);
        var ids = TemplateRules.Items(itemIds);
        var found = (await db.ListItemsByIdsAsync(workspaceId, [.. ids], ct)).ToDictionary(i => i.Id);
        List<ItemRow> items = [with(capacity: ids.Count),
            .. ids.Select(id => found.GetValueOrDefault(id) ?? throw new NotFoundException("TASKS_ITEM_NOT_FOUND", $"No task {id}"))];
        var people = items.Any(i => i.AssigneePersonId is not null || i.ReporterPersonId is not null)
            ? (await db.ListPeopleAsync(workspaceId, ct)).ToDictionary(p => p.Id, p => p.DisplayName)
            : new Dictionary<Guid, string>();
        return new ReportSource(template, sections, ReportData.Build(template.Name, items, people, clock.UtcNow));
    }

    public async Task<ReportSource> LoadTemplateAsync(IReadSession db, Guid workspaceId, Guid templateId, JsonObject data, CancellationToken ct)
    {
        var template = await db.GetTemplateAsync(workspaceId, templateId, ct)
            ?? throw new NotFoundException("TASKS_REPORTS_TEMPLATE_NOT_FOUND", "No such report template");
        data["title"] ??= HtmlText.Escape(template.Name);
        return new ReportSource(template, await db.ListLatestSectionsAsync(workspaceId, templateId, ct), data);
    }

    public string RenderSection(SectionRow section, JsonObject data) => Render(section.Html, data, section.SectionKey);

    public (string Html, string Css) RenderDocument(ReportSource source)
    {
        var sb = new StringBuilder("<!doctype html><html><head><meta charset=\"utf-8\"><title>").Append(HtmlText.Escape(source.Template.Name))
            .Append("</title></head><body>");
        foreach (var s in source.Sections.Where(s => s.Kind is "header" or "footer"))
            sb.Append("<div class=\"copilot-").Append(s.Kind).Append("\">").Append(RenderSection(s, source.Data)).Append("</div>");
        foreach (var s in source.Sections.Where(s => s.Kind is not ("header" or "footer")))
            sb.Append("<section class=\"copilot-section copilot-").Append(s.Kind).Append("\" data-key=\"").Append(s.SectionKey).Append("\">")
                .Append(RenderSection(s, source.Data)).Append("</section>");
        return (sb.Append("</body></html>").ToString(), PageCss + source.Template.Css);
    }

    private string Render(string html, JsonObject data, string field)
    {
        try
        {
            return renderer.Render(html, data);
        }
        catch (Exception e) when (e is FormatException or InvalidOperationException or KeyNotFoundException)
        {
            throw TemplateRules.Invalid(field, "template: " + e.Message);
        }
    }
}
