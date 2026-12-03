using System.Text.RegularExpressions;

namespace Copilot.Modules.Tasks.GitHub.Linking;

public static partial class PrKeys
{
    public const int MaxKeys = 20;

    public static string[] Extract(params string[] texts)
    {
        HashSet<string> keys = [with(StringComparer.Ordinal)];
        foreach (var text in texts)
            foreach (Match m in Key().Matches(text.Length > 20_000 ? text[..20_000] : text))
            {
                keys.Add(m.Value.ToUpperInvariant());
                if (keys.Count >= MaxKeys) return [.. keys];
            }
        return [.. keys];
    }

    [GeneratedRegex(@"(?<![A-Za-z0-9_])[A-Za-z][A-Za-z0-9_]{0,19}-[0-9]{1,9}(?![0-9])", RegexOptions.CultureInvariant)]
    private static partial Regex Key();
}
