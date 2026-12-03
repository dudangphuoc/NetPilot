using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Reports.Rendering;

public static class TemplateRules
{
    public const int MaxHtml = 200_000;
    public const int MaxSections = 100;
    public const int MaxItems = 100;

    public static readonly string[] Kinds = ["header", "footer", "block", "table", "signature"];

    public static string Name(string? name, string fallback)
    {
        var value = string.IsNullOrWhiteSpace(name) ? fallback.Trim() : name.Trim();
        return value.Length is >= 1 and <= 200 ? value : throw Invalid("name", "1–200 characters");
    }

    public static string Title(string? title, string fallback)
    {
        var value = string.IsNullOrWhiteSpace(title) ? fallback : title.Trim();
        return value.Length <= 200 ? value : throw Invalid("title", "At most 200 characters");
    }

    public static string Html(string html, string field) => html.Length <= MaxHtml ? html : throw Invalid(field, $"At most {MaxHtml} characters");

    public static void Sections(IReadOnlyList<SplitSection> sections)
    {
        if (sections.Count is 0 or > MaxSections) throw Invalid("file", $"The template must yield 1–{MaxSections} sections, got {sections.Count}");
        foreach (var s in sections)
        {
            if (!Kinds.Contains(s.Kind) || !IsKey(s.Key) || s.Title.Length is 0 or > 200)
                throw new UnavailableException("TASKS_REPORTS_SANDBOX_FAILED", $"Unexpected section {s.Key}/{s.Kind} from the sandbox");
            Html(s.Html, s.Key);
        }
    }

    public static bool IsKey(string key) => key.Length is >= 2 and <= 5 && key[0] == 's' && key.AsSpan(1).IndexOfAnyExceptInRange('0', '9') < 0;

    public static IReadOnlyList<Guid> Items(IReadOnlyList<Guid> ids)
    {
        var distinct = ids.Distinct().ToList();
        return distinct.Count <= MaxItems ? distinct : throw Invalid("item_ids", $"At most {MaxItems} tasks per report");
    }

    public static ValidationException Invalid(string field, string message) => new(new Dictionary<string, string> { [field] = message });
}
