namespace Copilot.Modules.Tasks.Public;

public sealed record PublicItem(int Number, string Title, string Body, string Status, bool Closed, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? ClosedAt, string? Assignee, Dictionary<string, string> Fields);
