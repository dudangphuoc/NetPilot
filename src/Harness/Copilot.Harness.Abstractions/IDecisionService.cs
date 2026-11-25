namespace Copilot.Harness;

/// <summary>Decision with BYOK resolution, hard deadline and a caller-supplied heuristic fallback (C-22).</summary>
public interface IDecisionService
{
    ValueTask<DecisionResult> DecideAsync(ProviderScope scope, DecisionRequest request, Func<DecisionResult>? heuristic, CancellationToken ct);
}
