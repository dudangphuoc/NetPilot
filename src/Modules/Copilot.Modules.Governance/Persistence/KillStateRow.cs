namespace Copilot.Modules.Governance.Persistence;

/// <summary>Kill switches that apply to a workspace: its own and the instance-wide one.</summary>
public sealed record KillStateRow(bool Workspace, bool Instance);
