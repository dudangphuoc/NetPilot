namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed record LayoutItem(Guid Id, string Key, string Title, string Status, bool Done, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    IReadOnlyDictionary<string, string> Values)
{
    public const string ItemIdKey = "item_id";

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
