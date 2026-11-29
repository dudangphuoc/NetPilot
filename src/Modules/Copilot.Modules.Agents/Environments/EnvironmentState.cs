namespace Copilot.Modules.Agents.Environments;

public sealed record EnvironmentState(string Name, EnvironmentSettings Settings, EnvironmentSettings Effective, Guid? UpdatedBy, DateTimeOffset? UpdatedAt,
    DateTimeOffset? PromotedAt);
