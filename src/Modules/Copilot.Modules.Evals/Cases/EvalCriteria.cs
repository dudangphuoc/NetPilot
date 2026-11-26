namespace Copilot.Modules.Evals.Cases;

/// <summary>Deterministic pass rules: the answer has every Contains (case-insensitive), none of NotContains, and the
/// run called every tool in Tools.</summary>
public sealed record EvalCriteria(string[] Contains, string[] NotContains, string[] Tools);
