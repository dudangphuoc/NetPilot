namespace Copilot.Modules.Governance.Policies;

public sealed record PolicyDocument(string Name, PolicyAction DefaultAction, IReadOnlyList<PolicyRule> Rules);
