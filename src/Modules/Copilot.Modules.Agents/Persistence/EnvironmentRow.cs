namespace Copilot.Modules.Agents.Persistence;

/// <summary>A stored environment: settings as JSON (EnvironmentSettings).</summary>
public sealed record EnvironmentRow(string Name, string Settings, Guid? UpdatedBy, DateTimeOffset UpdatedAt, DateTimeOffset? PromotedAt);
