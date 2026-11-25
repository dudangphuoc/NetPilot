namespace Copilot.Modules.Governance.Policies;

/// <summary>Condition AST: comparisons on string values (as AgentGovernance compares), and / or / not.</summary>
public abstract record Condition
{
    public abstract bool Evaluate(Func<string, string?> lookup);
}
