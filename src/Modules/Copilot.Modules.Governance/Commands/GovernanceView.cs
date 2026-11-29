namespace Copilot.Modules.Governance.Commands;

public sealed record GovernanceView(int? PolicyVersion, string? Yaml, bool WorkspaceKilled, bool InstanceKilled);
