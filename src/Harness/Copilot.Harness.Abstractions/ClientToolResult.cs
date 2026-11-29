namespace Copilot.Harness;

public sealed record ClientToolResult(string CallId, string ResultJson, bool IsError = false);
