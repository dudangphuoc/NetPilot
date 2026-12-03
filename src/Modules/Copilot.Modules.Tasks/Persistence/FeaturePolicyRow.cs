namespace Copilot.Modules.Tasks.Persistence;

public sealed record FeaturePolicyRow(string Feature, bool Enabled, string Settings, Guid? UpdatedBy, DateTimeOffset UpdatedAt);
