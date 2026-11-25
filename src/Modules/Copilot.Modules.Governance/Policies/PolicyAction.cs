namespace Copilot.Modules.Governance.Policies;

/// <summary>Policy actions (AgentGovernance format); ordered from least to most restrictive.</summary>
public enum PolicyAction { Allow, Log, Warn, RequireApproval, Deny }
