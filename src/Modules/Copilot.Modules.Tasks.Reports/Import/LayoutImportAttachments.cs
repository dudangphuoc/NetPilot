using System.Globalization;
using Copilot.Modules.Tasks.Reports.Layouts;

namespace Copilot.Modules.Tasks.Reports.Import;

public static class LayoutImportAttachments
{
    public static LayoutBody Resolve(LayoutBody body, IReadOnlyList<LayoutImportedFile> files)
    {
        var used = new HashSet<int>();
        var blocks = new List<LayoutBlock>();
        foreach (var b in body.Blocks ?? [])
            if (Map(b, files, used) is { } mapped) blocks.Add(mapped);
        var ids = blocks.Select(b => b.Id).Concat(body.Page?.Header?.Select(b => b.Id) ?? []).Concat(body.Page?.Footer?.Select(b => b.Id) ?? []).ToHashSet();
        for (var i = 0; i < files.Count && blocks.Count < LayoutRules.MaxBlocks; i++)
        {
            if (used.Contains(i)) continue;
            var id = "attachment-" + (i + 1).ToString(CultureInfo.InvariantCulture);
            while (!ids.Add(id)) id += "x";
            blocks.Add(LayoutImportFallback.Attachment(id, i, files)!);
        }
        return body with { Blocks = blocks };
    }

    private static LayoutBlock? Map(LayoutBlock b, IReadOnlyList<LayoutImportedFile> files, HashSet<int> used)
    {
        if (b.Type is not ("attachment" or "image")) return b;
        var known = b.FileId is { } id ? files.Select(f => f.Id).ToList().IndexOf(id) : -1;
        if (known >= 0)
        {
            used.Add(known);
            return b;
        }
        if (b.Text is { } t && t.StartsWith('#') && int.TryParse(t[1..], NumberStyles.None, CultureInfo.InvariantCulture, out var n)
            && LayoutImportFallback.Attachment(b.Id, n, files) is { } resolved)
        {
            used.Add(n);
            return resolved;
        }
        return b.Type == "image" && b.Text?.StartsWith("data:image/", StringComparison.Ordinal) == true ? b : null;
    }
}
