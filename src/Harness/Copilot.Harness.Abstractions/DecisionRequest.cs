namespace Copilot.Harness;

public sealed record DecisionRequest(string State, IReadOnlyList<DecisionQuestion> Questions, TimeSpan? Deadline = null, double? MinConfidence = null, string? Model = null);
