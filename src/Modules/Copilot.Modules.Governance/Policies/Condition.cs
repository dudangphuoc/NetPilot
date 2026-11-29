namespace Copilot.Modules.Governance.Policies;

public abstract record Condition
{
    public abstract bool Evaluate(Func<string, string?> lookup);
}
