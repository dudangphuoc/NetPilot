namespace Copilot.Modules.Tasks.Reports.Portfolio;

public sealed record LayoutPortfolioItemRow(Guid Id, Guid ProjectId, string Key, string Title, string Status, string StatusCategory, DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt, string Fields);
