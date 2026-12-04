using System.Globalization;
using System.Text.Json;
using Copilot.Modules.Tasks.Reports.Layouts;

namespace Copilot.Modules.Tasks.Reports.Portfolio;

public static class LayoutPortfolio
{
    private static readonly string[] Worst = ["Late", "At risk", "Needs update", "On track"];

    public static LayoutItem Item(LayoutPortfolioItemRow r, IReadOnlyDictionary<Guid, string> projectKeys)
    {
        var values = JsonSerializer.Deserialize(r.Fields, LayoutJson.Default.DictionaryStringString) ?? [];
        values["project"] = projectKeys.GetValueOrDefault(r.ProjectId) ?? "";
        values["project_id"] = r.ProjectId.ToString();
        return new LayoutItem(r.Id, r.Key, r.Title, r.Status, r.StatusCategory == "done", r.CreatedAt, r.UpdatedAt, values);
    }

    public static List<Dictionary<string, string>> Overview(IReadOnlyList<LayoutPortfolioProjectRow> projects, IReadOnlyList<LayoutItem> items)
    {
        var open = items.Where(i => !i.Done).ToLookup(i => i.Value("project_id"), StringComparer.Ordinal);
        return [.. projects.Select(p => Row(p, [.. open[p.Id.ToString()]]))];
    }

    private static Dictionary<string, string> Row(LayoutPortfolioProjectRow p, List<LayoutItem> open)
    {
        var health = Worst.FirstOrDefault(h => open.Any(i => Is(i, h))) ?? "";
        var forecast = open.Select(i => i.Value("forecast")).Where(f => f.Length > 0).DefaultIfEmpty("").Max(StringComparer.Ordinal) ?? "";
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["key"] = p.Key, ["name"] = p.Name, ["title"] = p.Name, ["health"] = health, ["status"] = health,
            ["on_track"] = Count(open, "On track"), ["at_risk"] = Count(open, "At risk"), ["late"] = Count(open, "Late"),
            ["needs_update"] = Count(open, "Needs update"),
            ["decisions"] = open.Count(i => i.Value("decision").Length > 0).ToString(CultureInfo.InvariantCulture),
            ["forecast"] = forecast, ["detail"] = health,
        };
    }

    private static string Count(List<LayoutItem> open, string health) => open.Count(i => Is(i, health)).ToString(CultureInfo.InvariantCulture);

    private static bool Is(LayoutItem i, string health) => string.Equals(i.Value("health"), health, StringComparison.OrdinalIgnoreCase);
}
