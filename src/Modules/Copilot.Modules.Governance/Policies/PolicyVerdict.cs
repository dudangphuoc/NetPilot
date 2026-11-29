namespace Copilot.Modules.Governance.Policies;

public sealed record PolicyVerdict(PolicyAction Action, string Rule, IReadOnlyList<string> Approvers);
