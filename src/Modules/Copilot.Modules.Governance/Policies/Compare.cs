namespace Copilot.Modules.Governance.Policies;

/// <summary>var == v, var != v, var in [..], var not in [..].</summary>
public sealed record Compare(string Variable, bool Equal, IReadOnlyList<string> Values) : Condition
{
    public override bool Evaluate(Func<string, string?> lookup) => Values.Contains(lookup(Variable) ?? "") == Equal;
}
