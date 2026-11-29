namespace Copilot.Modules.Governance.Policies;

public sealed record Not(Condition Inner) : Condition
{
    public override bool Evaluate(Func<string, string?> lookup) => !Inner.Evaluate(lookup);
}
