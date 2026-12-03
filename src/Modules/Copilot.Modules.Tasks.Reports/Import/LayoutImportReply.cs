using System.Text.Json.Nodes;
using Copilot.Modules.Tasks.Reports.Layouts;

namespace Copilot.Modules.Tasks.Reports.Import;

public static class LayoutImportReply
{
    public const string Dropped = "LAYOUT_BLOCK_DROPPED:";

    public static LayoutBody Parse(string reply, List<string> warnings)
    {
        var (start, end) = (reply.IndexOf('{', StringComparison.Ordinal), reply.LastIndexOf('}'));
        if (start < 0 || end <= start) throw LayoutRules.Invalid("body_json", "The model returned no JSON object");
        if (JsonNode.Parse(reply[start..(end + 1)]) is not JsonObject root) throw LayoutRules.Invalid("body_json", "The model returned no JSON object");
        Keep(root["blocks"] as JsonArray, warnings);
        Keep(root["page"]?["header"] as JsonArray, warnings);
        Keep(root["page"]?["footer"] as JsonArray, warnings);
        return LayoutValidator.Parse(root.ToJsonString());
    }

    private static void Keep(JsonArray? blocks, List<string> warnings)
    {
        if (blocks is null) return;
        for (var i = blocks.Count - 1; i >= 0; i--)
        {
            var type = blocks[i]?["type"] is JsonValue v && v.TryGetValue<string>(out var t) ? t : "";
            if (LayoutRules.Types.Contains(type)) continue;
            blocks.RemoveAt(i);
            var code = Dropped + (type.Length is > 0 and <= 40 ? type : "unknown");
            if (!warnings.Contains(code)) warnings.Add(code);
        }
    }
}
