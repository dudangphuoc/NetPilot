namespace Copilot.Harness;

public sealed record DecisionQuestion(string Id, DecisionKind Kind, string Instructions, IReadOnlyList<DecisionOption> Options);
