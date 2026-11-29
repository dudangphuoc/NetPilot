namespace Copilot.Modules.Tools.Catalog;

public sealed record ToolTestResult(string ResultJson, bool IsError, long LatencyMs);
