using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed record DecisionResult(IReadOnlyDictionary<string, DecisionAnswer> Answers, string DecidedBy, UsageDetails? Usage = null, string? Fallback = null)
{
    public double? MinConfidence => Answers.Values.Where(a => a.Confidence is not null).Select(a => a.Confidence).Min();
}
