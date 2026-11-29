namespace Copilot.Modules.Governance.Policies;

public sealed record Compare(string Variable, bool Equal, IReadOnlyList<string> Values) : Condition
{
    public override bool Evaluate(Func<string, string?> lookup) => Values.Contains(lookup(Variable) ?? "") == Equal;
}
