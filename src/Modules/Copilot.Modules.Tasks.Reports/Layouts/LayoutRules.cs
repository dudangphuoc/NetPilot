using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public static class LayoutRules
{
    public const int MaxBlocks = 200;
    public const int MaxText = 4000;
    public const int MaxRows = 500;

    public static readonly string[] Types =
        ["heading", "kicker", "paragraph", "callout", "banner", "stat_line", "bullet_list", "table", "image", "attachment", "summary", "page_break"];

    public static readonly string[] Tones = ["info", "warning", "danger", "neutral"];

    public static readonly string[] Sources =
        ["project", "items", "health_counts", "decisions", "commitments", "delivered", "next_commitments", "changes", "insights", "attachments", "portfolio_overview"];

    public static readonly string[] PageNumbers = ["page_x_of_y", "page_x", "none"];

    public static ValidationException Invalid(string field, string message) => new(new Dictionary<string, string> { [field] = message });

    public static string Name(string? name) =>
        name?.Trim() is { Length: >= 1 and <= 200 } value ? value : throw Invalid("name", "1–200 characters");
}
