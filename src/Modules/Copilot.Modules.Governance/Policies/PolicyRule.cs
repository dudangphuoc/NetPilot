namespace Copilot.Modules.Governance.Policies;

public sealed record PolicyRule(string Name, Condition Condition, string ConditionText, PolicyAction Action, IReadOnlyList<string> Approvers, int Priority);
