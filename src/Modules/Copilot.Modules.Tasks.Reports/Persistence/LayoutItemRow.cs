namespace Copilot.Modules.Tasks.Reports.Persistence;

public sealed record LayoutItemRow(Guid Id, string Key, string Title, string Status, string StatusCategory, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string Fields);
