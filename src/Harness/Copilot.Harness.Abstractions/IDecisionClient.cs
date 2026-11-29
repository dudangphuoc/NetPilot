namespace Copilot.Harness;

public interface IDecisionClient
{
    ValueTask<DecisionResult> DecideAsync(DecisionRequest request, CancellationToken ct);
}
