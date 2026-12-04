using System.Globalization;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed class LayoutDataSet(ProjectDetailRow? project, LayoutPeriod period, IReadOnlyList<LayoutItem> items, IReadOnlySet<string> fields,
    IReadOnlyList<LayoutChange> changes, IReadOnlyList<Dictionary<string, string>>? portfolio = null)
{
    public const string PortfolioOnly = "LAYOUT_PORTFOLIO_OVERVIEW_ONLY";

    private readonly List<string> notes = [];

    public static readonly (string Key, string Label)[] Health = [("on_track", "On track"), ("at_risk", "At risk"), ("late", "Late"), ("needs_update", "Needs update")];

    public static readonly string[] ItemSources = ["items", "decisions", "commitments", "delivered", "next_commitments"];

    private static readonly string[] Builtins = ["key", "title", "status", "detail", "project", "shift"];

    public ProjectDetailRow? Project => project;

    public LayoutPeriod Period => period;

    public IReadOnlyList<LayoutItem> Items => items;

    public IReadOnlyList<string> Notes => notes;

    public void Note(string warning)
    {
        if (!notes.Contains(warning)) notes.Add(warning);
    }

    public Dictionary<string, int> Counts()
    {
        var counts = Health.ToDictionary(h => h.Key, h => items.Count(i => !i.Done && string.Equals(i.Value("health"), h.Label, StringComparison.OrdinalIgnoreCase)));
        counts["decisions"] = items.Count(Decision);
        return counts;
    }

    public string? Placeholder(string name) => name switch
    {
        "project.name" => project?.Name ?? "",
        "project.key" => project?.Key ?? "",
        "period.start" => LayoutPeriod.Day(period.Start),
        "period.end" => LayoutPeriod.Day(period.End),
        _ when name.StartsWith("counts.", StringComparison.Ordinal) && Counts().TryGetValue(name[7..], out var n) => n.ToString(CultureInfo.InvariantCulture),
        _ => null,
    };

    public void RequireField(string field, List<string> warnings)
    {
        if ((project is null && portfolio is null) || Builtins.Contains(field.Trim().ToLowerInvariant()) || fields.Contains(field.Trim().ToLowerInvariant())) return;
        var code = "LAYOUT_MISSING_FIELD:" + field.Trim();
        if (!warnings.Contains(code)) warnings.Add(code);
    }

    public List<Dictionary<string, string>> Rows(LayoutBinding binding, List<string> warnings)
    {
        foreach (var f in Needs(binding.Source)) RequireField(f, warnings);
        var rows = Source(binding.Source, warnings);
        return [.. Filter(rows, binding.Filter).Take(binding.Limit ?? LayoutRules.MaxRows)];
    }

    private List<Dictionary<string, string>> Source(string source, List<string> warnings) => source switch
    {
        "project" => project is null ? [] : [Map(("key", project.Key), ("name", project.Name), ("title", project.Name), ("description", project.ShortDescription))],
        "items" => [.. items.Select(i => i.Row())],
        "health_counts" => [.. Health.Select(h => Map(("health", h.Label), ("count", Counts()[h.Key].ToString(CultureInfo.InvariantCulture))))],
        "decisions" => [.. items.Where(Decision).Select(i => i.Row(i.Value("decision")))],
        "commitments" => [.. items.Where(Slipping).Select(Commitment)],
        "delivered" => [.. items.Where(i => i.Done && Within(i.UpdatedAt)).Select(i => i.Row())],
        "next_commitments" => [.. items.Where(Upcoming).Select(i => i.Row(i.Value("commitment")))],
        "changes" => [.. changes.Select(c => Map(("key", c.Key), ("title", c.Title), ("change", c.Change), ("detail", c.Change)))],
        "insights" => [.. items.GroupBy(i => i.Status).Select(g => Map(("status", g.Key), ("count", g.Count().ToString(CultureInfo.InvariantCulture))))],
        "portfolio_overview" => portfolio is null ? ProjectScoped(warnings) : [.. portfolio.Select(r => new Dictionary<string, string>(r, StringComparer.OrdinalIgnoreCase))],
        _ => [],
    };

    private static IEnumerable<string> Needs(string source) => source switch
    {
        "decisions" => ["Decision"],
        "commitments" => ["Commitment", "Forecast", "Forecast reason"],
        "next_commitments" => ["Commitment"],
        "health_counts" => ["Health"],
        _ => [],
    };

    private static List<Dictionary<string, string>> ProjectScoped(List<string> warnings)
    {
        if (!warnings.Contains(PortfolioOnly)) warnings.Add(PortfolioOnly);
        return [];
    }

    private static IEnumerable<Dictionary<string, string>> Filter(List<Dictionary<string, string>> rows, string? filter)
    {
        if (filter?.Split('=', 2) is not [var field, var value]) return rows;
        return rows.Where(r => string.Equals(r.GetValueOrDefault(field.Trim()) ?? "", value.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static Dictionary<string, string> Map(params (string Key, string Value)[] pairs) =>
        pairs.ToDictionary(p => p.Key, p => p.Value, StringComparer.OrdinalIgnoreCase);

    private static Dictionary<string, string> Commitment(LayoutItem i)
    {
        var row = i.Row(i.Value("forecast reason"));
        row["shift"] = $"{i.Value("commitment")} → {i.Value("forecast")}";
        return row;
    }

    private static bool Decision(LayoutItem i) => !i.Done && i.Value("decision").Length > 0;

    private static bool Slipping(LayoutItem i) => !i.Done && i.Value("forecast").Length > 0 && i.Value("forecast") != i.Value("commitment");

    private bool Within(DateTimeOffset at) => DateOnly.FromDateTime(at.UtcDateTime) is var d && d >= period.Start && d <= period.End;

    private bool Upcoming(LayoutItem i) =>
        !i.Done && DateOnly.TryParseExact(i.Value("commitment"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
        && d > period.End && d <= period.End.AddDays(14);
}
