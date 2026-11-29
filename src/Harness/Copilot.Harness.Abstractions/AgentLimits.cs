namespace Copilot.Harness;

public sealed record AgentLimits(int MaxSteps = 16, int ToolTimeoutSeconds = 60);
