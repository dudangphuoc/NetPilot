namespace Copilot.Harness;

/// <summary>One typed question. Choice: Options are key + description. Score: Options are the rubric levels in
/// order (key ignored). Noul: optional Options "true"/"false" describing each side.</summary>
public sealed record DecisionQuestion(string Id, DecisionKind Kind, string Instructions, IReadOnlyList<DecisionOption> Options);
