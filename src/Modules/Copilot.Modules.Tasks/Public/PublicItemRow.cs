namespace Copilot.Modules.Tasks.Public;

public sealed record PublicItemRow(int Number, string Title, string Body, string Status, bool Closed, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? ClosedAt, string? Assignee, string Fields);
