namespace Copilot.Modules.Evals.Cases;

/// <summary>Pass rules: Contains / NotContains (answer, case-insensitive), Tools called, NoTools (no real tool), Args
/// ("tool: a|b" — a call of that tool has a or b in its arguments), C-50.</summary>
public sealed record EvalCriteria(string[] Contains, string[] NotContains, string[] Tools, bool NoTools = false, string[]? Args = null);
