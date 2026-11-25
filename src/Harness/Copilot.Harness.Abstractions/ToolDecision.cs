namespace Copilot.Harness;

/// <summary>Outcome of the tool middleware chain for one call; Rule names the policy rule that decided.</summary>
public sealed record ToolDecision(ToolDecisionKind Kind, string Rule, string Reason)
{
    public static ToolDecision Allow { get; } = new(ToolDecisionKind.Allow, "", "");
}
