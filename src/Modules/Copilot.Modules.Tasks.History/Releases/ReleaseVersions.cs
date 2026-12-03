using System.Text.RegularExpressions;
using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.History.Releases;

public static partial class ReleaseVersions
{
    public const string First = "0.1.0";

    public static string SuggestNext(string? previous)
    {
        if (previous is null || SemVer().Match(previous) is not { Success: true } m) return First;
        var minor = long.Parse(m.Groups["minor"].Value, System.Globalization.CultureInfo.InvariantCulture) + 1;
        return $"{m.Groups["prefix"].Value}{m.Groups["major"].Value}.{minor}.0";
    }

    public static string Require(string version)
    {
        var v = version.Trim();
        return v.Length is > 0 and <= 64 && !v.Any(char.IsWhiteSpace)
            ? v
            : throw new ValidationException(new Dictionary<string, string> { ["version"] = "1–64 characters without spaces, for example 1.4.0" });
    }

    [GeneratedRegex(@"^(?<prefix>v?)(?<major>\d{1,9})\.(?<minor>\d{1,9})\.(?<patch>\d{1,9})")]
    private static partial Regex SemVer();
}
