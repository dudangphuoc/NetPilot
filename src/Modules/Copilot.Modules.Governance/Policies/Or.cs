namespace Copilot.Modules.Governance.Policies;

public sealed record Or(Condition Left, Condition Right) : Condition
{
    public override bool Evaluate(Func<string, string?> lookup) => Left.Evaluate(lookup) || Right.Evaluate(lookup);
}
