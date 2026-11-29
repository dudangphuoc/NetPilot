namespace Copilot.Harness;

public sealed record DecisionAnswer(DecisionKind Kind, string? Choice = null, double? Score = null, double? Value = null, double? Confidence = null,
    IReadOnlyDictionary<string, double>? Probabilities = null);
