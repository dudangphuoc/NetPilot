namespace Copilot.Modules.Tasks.Persistence;

public sealed record ProjectRow(Guid Id, string Key, string Name, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
