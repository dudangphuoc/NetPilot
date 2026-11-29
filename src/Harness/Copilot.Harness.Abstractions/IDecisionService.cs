namespace Copilot.Harness;

public interface IDecisionService
{
    ValueTask<DecisionResult> DecideAsync(ProviderScope scope, DecisionRequest request, Func<DecisionResult>? heuristic, CancellationToken ct);
}
