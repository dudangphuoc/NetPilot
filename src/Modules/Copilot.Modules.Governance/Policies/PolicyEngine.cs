namespace Copilot.Modules.Governance.Policies;

public static class PolicyEngine
{
    public const string DefaultSideEffectRule = "default-side-effect";

    public static PolicyVerdict Evaluate(PolicyDocument? policy, PolicyInput input)
    {
        string? Lookup(string name) => name switch
        {
            "tool_name" or "tool" => input.Tool,
            "side_effect" => input.SideEffect ? "true" : "false",
            "agent" => input.Agent,
            _ when name.StartsWith("args.", StringComparison.Ordinal) => input.Arguments.GetValueOrDefault(name[5..]),
            _ => input.Arguments.GetValueOrDefault(name),
        };
        var match = policy?.Rules.Where(r => r.Condition.Evaluate(Lookup)).OrderByDescending(r => r.Priority).ThenByDescending(r => r.Action).FirstOrDefault();
        if (match is not null) return new PolicyVerdict(match.Action, match.Name, match.Approvers);
        var fallback = policy?.DefaultAction ?? PolicyAction.Allow;
        return input.SideEffect && fallback != PolicyAction.Deny
            ? new PolicyVerdict(PolicyAction.RequireApproval, DefaultSideEffectRule, [])
            : new PolicyVerdict(fallback, "default", []);
    }
}
