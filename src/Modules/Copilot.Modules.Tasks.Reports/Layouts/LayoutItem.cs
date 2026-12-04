using Copilot.Modules.Tasks.Reports.Rendering;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed record LayoutItem(Guid Id, string Key, string Title, string Status, bool Done, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    IReadOnlyDictionary<string, string> Values)
{
    public const string ItemIdKey = "item_id";
    public const string ProjectIdKey = "project_id";

    public static string Attributes(IReadOnlyDictionary<string, string> row)
    {
        if (row.GetValueOrDefault(ItemIdKey) is not { Length: > 0 } id) return "";
        var project = row.GetValueOrDefault(ProjectIdKey) is { Length: > 0 } p ? $" data-project-id=\"{HtmlText.Escape(p)}\"" : "";
        return $" data-item-id=\"{HtmlText.Escape(id)}\"{project}";
    }

    public string Value(string field) => field.Trim().ToLowerInvariant() switch
    {
        "key" => Key,
        "title" => Title,
        "status" => Status,
        var name => Values.GetValueOrDefault(name) ?? "",
    };

    public Dictionary<string, string> Row(string detail = "")
    {
        var row = new Dictionary<string, string>(Values, StringComparer.OrdinalIgnoreCase) { ["key"] = Key, ["title"] = Title, ["status"] = Status };
        row["detail"] = detail;
        row[ItemIdKey] = Id.ToString();
        return row;
    }
}
