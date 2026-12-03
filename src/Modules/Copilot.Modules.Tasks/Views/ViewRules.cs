using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Views;

public static class ViewRules
{
    public static string Name(string? name)
    {
        var n = (name ?? "").Trim();
        return n.Length is >= 1 and <= 80 ? n : throw Invalid("name", "1–80 characters");
    }

    public static string Layout(string? layout)
    {
        var l = (layout ?? "").Trim().ToLowerInvariant();
        return ViewLayouts.IsValid(l) ? l : throw Invalid("layout", "table, board or roadmap");
    }

    public static ViewConfig Normalize(string layout, ViewConfig? config, List<ProjectFieldView> fields)
    {
        var c = config ?? new ViewConfig();
        var filter = string.IsNullOrWhiteSpace(c.Filter) ? null : c.Filter.Trim();
        ViewFilter.Parse(filter, [.. fields.Select(f => f.Field.Name)]);
        var zoom = string.IsNullOrWhiteSpace(c.Zoom) ? "month" : c.Zoom.Trim().ToLowerInvariant();
        if (zoom is not ("month" or "quarter" or "year")) throw Invalid("zoom", "month, quarter or year");
        var visible = (c.VisibleFields ?? []).Select(v => v.Trim()).Where(v => v.Length > 0).Distinct().ToArray();
        if (visible.Length > 50 || visible.Any(v => v.Length > 80)) throw Invalid("visible_fields", "At most 50 entries of 1–80 characters");
        var normalized = new ViewConfig(filter, Blank(c.Sort), Blank(c.GroupBy), Blank(c.ColumnField), visible, Blank(c.StartField), Blank(c.TargetField), zoom);
        ViewPlan.Of(layout, normalized, fields);
        return normalized;
    }

    public static async Task<ViewRow> RequireAsync(IReadSession db, ProjectDetailRow project, Guid viewId, CancellationToken ct)
    {
        var view = await db.ViewGetAsync(project.WorkspaceId, viewId, ct);
        return view is not null && view.ProjectId == project.Id ? view : throw new NotFoundException("TASKS_VIEW_NOT_FOUND", "No such view");
    }

    public static ValidationException Invalid(string field, string message) => new(new Dictionary<string, string> { [field] = message });

    private static string? Blank(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}
