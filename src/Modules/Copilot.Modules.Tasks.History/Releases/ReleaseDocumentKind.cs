using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.History.Releases;

public static class ReleaseDocumentKind
{
    public const string Changes = "changes";
    public const string UserGuide = "user_guide";
    public const string CheatSheet = "cheat_sheet";

    public static readonly string[] All = [Changes, UserGuide, CheatSheet];

    public static string Require(string? kind)
    {
        var value = string.IsNullOrWhiteSpace(kind) ? Changes : kind.Trim();
        return All.Contains(value, StringComparer.Ordinal)
            ? value
            : throw new ValidationException(new Dictionary<string, string> { ["kind"] = "One of changes, user_guide, cheat_sheet" });
    }
}
