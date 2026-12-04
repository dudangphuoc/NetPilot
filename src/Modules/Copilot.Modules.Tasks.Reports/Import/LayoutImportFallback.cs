using System.Text.Json.Nodes;
using Copilot.Modules.Tasks.Reports.Layouts;

namespace Copilot.Modules.Tasks.Reports.Import;

public static class LayoutImportFallback
{
    public static LayoutBody Build(JsonArray blocks, IReadOnlyList<LayoutImportedFile> files)
    {
        var list = new List<LayoutBlock>();
        foreach (var node in blocks.OfType<JsonObject>())
        {
            if (list.Count >= LayoutRules.MaxBlocks) break;
            if (Block(node, "b" + (list.Count + 1), files) is { } block) list.Add(block);
        }
        return new LayoutBody(1, new LayoutPage(PageNumbers: "page_x_of_y"), list);
    }

    public static string Clean(string? text)
    {
        var value = (text ?? "").Replace('<', '‹').Trim();
        return value.Length > LayoutRules.MaxText ? value[..LayoutRules.MaxText] : value;
    }

    public static LayoutBlock? Attachment(string id, int? index, IReadOnlyList<LayoutImportedFile> files) =>
        index is { } i && i >= 0 && i < files.Count ? new LayoutBlock(id, "attachment", Clean(files[i].Name), FileId: files[i].Id) : null;

    private static LayoutBlock? Block(JsonObject n, string id, IReadOnlyList<LayoutImportedFile> files)
    {
        var text = Clean(Text(n, "text"));
        return Text(n, "type") switch
        {
            "heading" when text.Length > 0 => new LayoutBlock(id, "heading", text, Math.Clamp(Int(n, "level") ?? 2, 1, 4)),
            "paragraph" when text.Length > 0 => new LayoutBlock(id, "paragraph", text),
            "bullet_list" when text.Length > 0 => new LayoutBlock(id, "bullet_list", text),
            "table" => Table(id, n["rows"] as JsonArray),
            "image" => Attachment(id, Int(n, "attachment"), files),
            _ => null,
        };
    }

    private static LayoutBlock? Table(string id, JsonArray? rows)
    {
        List<List<string>> cells = [.. (rows ?? []).OfType<JsonArray>().Take(LayoutRules.MaxRows + 1)
            .Select(r => r.Select(c => Clean(c is JsonValue v && v.TryGetValue<string>(out var s) ? s : c?.ToJsonString() ?? "")).ToList())];
        if (cells.Count == 0 || cells[0].Count == 0) return null;
        return new LayoutBlock(id, "table", Columns: [.. cells[0].Select(h => new LayoutColumn(h))], Rows: [.. cells.Skip(1)]);
    }

    private static string Text(JsonObject o, string name) => o[name] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    private static int? Int(JsonObject o, string name) => o[name] is JsonValue v && v.TryGetValue<int>(out var i) ? i : null;
}
