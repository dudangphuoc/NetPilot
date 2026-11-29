namespace Copilot.Modules.Agents.Persistence;

public sealed record EnvironmentRow(string Name, string Settings, Guid? UpdatedBy, DateTimeOffset UpdatedAt, DateTimeOffset? PromotedAt);
