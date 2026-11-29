using Copilot.Harness;

namespace Copilot.Scenarios;

public sealed class SideEffectApproval : IToolMiddleware
{
    public int Order => 100;

    public ValueTask<ToolDecision> DecideAsync(ToolCallContext call, CancellationToken cancellationToken) => ValueTask.FromResult(
        call.Tool == "ticket_delete" ? new ToolDecision(ToolDecisionKind.Deny, "deny-delete", "Deleting tickets is not allowed")
        : call.SideEffect ? new ToolDecision(ToolDecisionKind.RequireApproval, "side-effect-default", "Side-effect tool")
        : ToolDecision.Allow);
}
