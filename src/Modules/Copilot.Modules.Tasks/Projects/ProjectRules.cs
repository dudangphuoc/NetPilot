using System.Text.RegularExpressions;
using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Projects;

public static partial class ProjectRules
{
    public const int MaxSummary = 300;
    public const int MaxReadme = 100_000;

    public static (string Key, string Name, string Summary) Normalize(string key, string name, string? summary)
    {
        var (k, n, s) = (key.Trim().ToUpperInvariant(), name.Trim(), summary?.Trim() ?? "");
        var errors = new Dictionary<string, string>();
        if (!KeyPattern().IsMatch(k)) errors["key"] = "A letter then up to 19 letters, digits or _";
        if (n.Length is 0 or > 200) errors["name"] = "1–200 characters";
        if (s.Length > MaxSummary) errors["short_description"] = $"At most {MaxSummary} characters";
        return errors.Count > 0 ? throw new ValidationException(errors) : (k, n, s);
    }

    public static (string? Owner, string? Name) Repo(string? owner, string? name)
    {
        var (o, n) = (owner?.Trim() ?? "", name?.Trim() ?? "");
        if (o.Length == 0 && n.Length == 0) return (null, null);
        if (o.Length is 0 or > 100 || n.Length is 0 or > 100)
            throw new ValidationException(new Dictionary<string, string> { ["default_repo"] = "Owner and name together, each 1–100 characters" });
        return (o, n);
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_]{0,19}$")]
    private static partial Regex KeyPattern();
}
