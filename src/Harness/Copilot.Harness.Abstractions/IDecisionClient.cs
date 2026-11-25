namespace Copilot.Harness;

/// <summary>Wire client for one decision protocol (TypeSafe System One). No MEAI/MAF equivalent (C-05).</summary>
public interface IDecisionClient
{
    ValueTask<DecisionResult> DecideAsync(DecisionRequest request, CancellationToken ct);
}
