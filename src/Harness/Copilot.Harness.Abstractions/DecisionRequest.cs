namespace Copilot.Harness;

/// <summary>State + typed questions (04 §11.2). Deadline defaults to 1.5 s; MinConfidence below which the
/// heuristic wins.</summary>
public sealed record DecisionRequest(string State, IReadOnlyList<DecisionQuestion> Questions, TimeSpan? Deadline = null, double? MinConfidence = null, string? Model = null);
