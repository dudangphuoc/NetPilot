namespace Copilot.Harness;

/// <summary>What a tool middleware sees about a call before it runs.</summary>
public sealed record ToolCallContext(string RunId, string Agent, string? UserId, string CallId, string Tool, IReadOnlyDictionary<string, object?> Arguments, bool SideEffect,
    string? WorkspaceId = null, string Environment = RunEnvironment.Prod);
