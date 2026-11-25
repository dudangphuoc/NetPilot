namespace Copilot.CodeGate;

/// <summary>Rules that fail the gate; the others are reported only until their refactor phase turns them on.</summary>
public static class RuleSet
{
    private static readonly HashSet<string> Enforced = ["CPMIG001", "CPSQL001", "CPSQL010", "CPSQL020", "CPARCH001", "CPARCH002", "CPAPI001", "CPCODE002", "CPCODE001", "CPCODE003", "CPCODE004"];

    public static bool IsEnforced(string rule) => Enforced.Contains(rule);
}
