namespace Copilot.Modules.Evals.Cases;

public sealed record EvalCriteria(string[] Contains, string[] NotContains, string[] Tools, bool NoTools = false, string[]? Args = null);
