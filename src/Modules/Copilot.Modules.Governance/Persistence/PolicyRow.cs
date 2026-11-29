namespace Copilot.Modules.Governance.Persistence;

public sealed record PolicyRow(int Version, string Yaml, DateTimeOffset CreatedAt);
