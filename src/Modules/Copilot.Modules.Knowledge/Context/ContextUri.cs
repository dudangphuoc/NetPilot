using System.Text.RegularExpressions;

namespace Copilot.Modules.Knowledge.Context;

public static partial class ContextUri
{
    public const string Scheme = "context://";

    private const int MaxPathLength = 512;

    public static string Format(string layer, string pack, string path) => $"{Scheme}{layer}/{pack}/{path}";

    public static bool TryParse(string uri, out string layer, out string pack, out string path)
    {
        layer = pack = path = "";
        if (!uri.StartsWith(Scheme, StringComparison.Ordinal)) return false;
        var rest = uri.AsSpan(Scheme.Length);
        var first = rest.IndexOf('/');
        if (first <= 0) return false;
        var afterLayer = rest[(first + 1)..];
        var second = afterLayer.IndexOf('/');
        if (second <= 0) return false;
        var l = rest[..first].ToString();
        var n = afterLayer[..second].ToString();
        var p = afterLayer[(second + 1)..].ToString();
        if (Array.IndexOf(ContextLayers.All, l) < 0 || !IsPackName(n) || !IsPath(p)) return false;
        (layer, pack, path) = (l, n, p);
        return true;
    }

    public static bool IsPackName(string name) => PackName().IsMatch(name);

    public static bool IsPath(string path)
    {
        if (path.Length is 0 or > MaxPathLength || path[0] == '/') return false;
        foreach (var c in path)
            if (c == '\\' || char.IsControl(c)) return false;
        foreach (var segment in path.Split('/'))
            if (segment is "." or "..") return false;
        return true;
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,63}\\z")]
    private static partial Regex PackName();
}
