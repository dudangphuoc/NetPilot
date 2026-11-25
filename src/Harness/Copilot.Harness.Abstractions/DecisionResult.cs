using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Answers keyed by question id; DecidedBy is "model:&lt;name&gt;" or "heuristic" (+ why the model was not
/// used in Fallback).</summary>
public sealed record DecisionResult(IReadOnlyDictionary<string, DecisionAnswer> Answers, string DecidedBy, UsageDetails? Usage = null, string? Fallback = null)
{
    public double? MinConfidence => Answers.Values.Where(a => a.Confidence is not null).Select(a => a.Confidence).Min();
}
