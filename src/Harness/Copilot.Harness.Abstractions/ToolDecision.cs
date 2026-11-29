namespace Copilot.Harness;

public sealed record ToolDecision(ToolDecisionKind Kind, string Rule, string Reason)
{
    public static ToolDecision Allow { get; } = new(ToolDecisionKind.Allow, "", "");
}
