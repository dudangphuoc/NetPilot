namespace Copilot.Modules.Agents.Environments;

/// <summary>One environment: its pins (Settings) and what its runs use now (Effective: pins, else latest).</summary>
public sealed record EnvironmentState(string Name, EnvironmentSettings Settings, EnvironmentSettings Effective, Guid? UpdatedBy, DateTimeOffset? UpdatedAt,
    DateTimeOffset? PromotedAt);
