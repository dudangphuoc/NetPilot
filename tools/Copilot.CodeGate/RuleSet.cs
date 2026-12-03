namespace Copilot.CodeGate;

public static class RuleSet
{
    private static readonly HashSet<string> Enforced = ["CPMIG001", "CPSQL001", "CPSQL010", "CPSQL020", "CPARCH001", "CPARCH002", "CPAPI001", "CPCODE002", "CPCODE001", "CPCODE003", "CPCODE004", "CPSLN001"];

    public static bool IsEnforced(string rule) => Enforced.Contains(rule);
}
