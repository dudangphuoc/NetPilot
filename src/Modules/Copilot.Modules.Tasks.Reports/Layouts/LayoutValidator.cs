using System.Text.Json;
using System.Text.RegularExpressions;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public static partial class LayoutValidator
{
    public static LayoutBody Parse(string json)
    {
        LayoutBody? body;
        try
        {
            body = JsonSerializer.Deserialize(json, LayoutJson.Default.LayoutBody);
        }
        catch (JsonException e)
        {
            throw LayoutRules.Invalid("body_json", "Not a report layout: " + e.Message);
        }
        if (body is null) throw LayoutRules.Invalid("body_json", "Not a report layout");
        Validate(body);
        return body;
    }

    public static string Serialize(LayoutBody body) => JsonSerializer.Serialize(body, LayoutJson.Default.LayoutBody);

    public static void Validate(LayoutBody body)
    {
        if (body.Schema != 1) throw LayoutRules.Invalid("schema", "Only schema 1 is supported");
        if (body.Language is not null && !ReportLanguage.IsKnown(body.Language)) throw LayoutRules.Invalid("language", "Language must be 'vi' or 'en'");
        Page(body.Page ?? new LayoutPage());
        List<LayoutBlock> all = [.. body.Blocks ?? [], .. body.Page?.Header ?? [], .. body.Page?.Footer ?? []];
        if (all.Count > LayoutRules.MaxBlocks) throw LayoutRules.Invalid("blocks", $"At most {LayoutRules.MaxBlocks} blocks");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var b in all) Block(b, ids);
    }

    private static void Page(LayoutPage page)
    {
        if (page.Size is not (null or "A4" or "Letter")) throw LayoutRules.Invalid("page.size", "A4 or Letter");
        if (page.Orientation is not (null or "portrait" or "landscape")) throw LayoutRules.Invalid("page.orientation", "portrait or landscape");
        if (page.MarginMm is < 5 or > 40) throw LayoutRules.Invalid("page.margin_mm", "5–40");
        if (page.PageNumbers is { } n && !LayoutRules.PageNumbers.Contains(n)) throw LayoutRules.Invalid("page.page_numbers", "page_x_of_y, page_x or none");
        if (page.Accent is { } a && !Accent().IsMatch(a)) throw LayoutRules.Invalid("page.accent", "A color like #1f6feb");
    }

    private static void Block(LayoutBlock b, HashSet<string> ids)
    {
        if (b.Id is not { Length: >= 1 and <= 64 } || !ids.Add(b.Id)) throw LayoutRules.Invalid("blocks.id", $"Every block needs a unique id (got '{b.Id}')");
        if (!LayoutRules.Types.Contains(b.Type)) throw LayoutRules.Invalid($"blocks.{b.Id}.type", $"Unknown block type '{b.Type}'");
        if (b.Tone is { } tone && !LayoutRules.Tones.Contains(tone)) throw LayoutRules.Invalid($"blocks.{b.Id}.tone", "info, warning, danger or neutral");
        if (b.Level is < 1 or > 4) throw LayoutRules.Invalid($"blocks.{b.Id}.level", "1–4");
        if (b.Binding is { } bind && !LayoutRules.Sources.Contains(bind.Source))
            throw LayoutRules.Invalid($"blocks.{b.Id}.binding", $"Unknown source '{bind.Source}'");
        if (b.Binding is { Limit: < 1 or > LayoutRules.MaxRows }) throw LayoutRules.Invalid($"blocks.{b.Id}.binding.limit", $"1–{LayoutRules.MaxRows}");
        List<string> texts = [b.Text ?? "", b.Binding?.Filter ?? "", .. (b.Columns ?? []).SelectMany(c => new[] { c.Header, c.Field ?? "" }),
            .. (b.Rows ?? []).SelectMany(r => r)];
        if (b.Rows is { Count: > LayoutRules.MaxRows }) throw LayoutRules.Invalid($"blocks.{b.Id}.rows", $"At most {LayoutRules.MaxRows} rows");
        foreach (var t in texts) Text(b.Id, t);
    }

    private static void Text(string id, string text)
    {
        if (text.Length > LayoutRules.MaxText) throw LayoutRules.Invalid($"blocks.{id}.text", $"At most {LayoutRules.MaxText} characters");
        if (RawHtml().IsMatch(text)) throw LayoutRules.Invalid($"blocks.{id}.text", "Raw HTML is not allowed");
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex Accent();

    [GeneratedRegex(@"<\s*[a-zA-Z/!?]")]
    private static partial Regex RawHtml();
}
