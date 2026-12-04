namespace Copilot.Modules.Tasks.Portfolio;

public sealed record PortfolioItemRow(Guid Id, Guid ProjectId, string ProjectKey, string Key, string Title, string Status, string StatusCategory,
    Guid? AssigneeUserId, string? AssigneeName, DateTimeOffset? DueAt, string Health, DateTimeOffset UpdatedAt, bool Writable,
    string[] Labels, string Priority, string Type);
