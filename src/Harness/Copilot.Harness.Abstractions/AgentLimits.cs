namespace Copilot.Harness;

/// <summary>Per-agent limits (20/04 §1 defaults).</summary>
public sealed record AgentLimits(int MaxSteps = 16, int ToolTimeoutSeconds = 60);
