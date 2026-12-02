namespace Copilot.Modules.Knowledge.Connectors.Git;

public static class GitArchivePath
{
    public static bool TryNormalize(string raw, out string path)
    {
        path = "";
        if (raw.Length == 0 || raw.StartsWith('/') || raw.Contains('\\') || raw.Contains('\0')) return false;
        var segments = raw.Split('/');
        if (segments.Length < 2) return false;
        foreach (var segment in segments)
            if (segment.Length == 0 || segment is "." or ".." || segment.Any(char.IsControl)) return false;
        path = string.Join('/', segments, 1, segments.Length - 1);
        return true;
    }

    public static bool IsUnder(string path, string folder) =>
        folder.Length == 0 || path.StartsWith(folder + "/", StringComparison.Ordinal);
}
