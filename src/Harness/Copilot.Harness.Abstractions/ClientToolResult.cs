namespace Copilot.Harness;

/// <summary>Result of a client-side tool call, sent back by the caller.</summary>
public sealed record ClientToolResult(string CallId, string ResultJson, bool IsError = false);
