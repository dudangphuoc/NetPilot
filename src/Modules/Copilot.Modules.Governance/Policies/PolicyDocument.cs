namespace Copilot.Modules.Governance.Policies;

/// <summary>A parsed policy pack: default action and rules (highest priority wins, ties → most restrictive).</summary>
public sealed record PolicyDocument(string Name, PolicyAction DefaultAction, IReadOnlyList<PolicyRule> Rules);
