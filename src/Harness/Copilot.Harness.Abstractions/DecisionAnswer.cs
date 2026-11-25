namespace Copilot.Harness;

/// <summary>Choice → Choice; Score → Score (expected level); Noul → Value (probability of yes). Confidence is null
/// for Noul and for heuristic answers that do not state one.</summary>
public sealed record DecisionAnswer(DecisionKind Kind, string? Choice = null, double? Score = null, double? Value = null, double? Confidence = null,
    IReadOnlyDictionary<string, double>? Probabilities = null);
