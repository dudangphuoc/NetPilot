namespace Copilot.Modules.Runs.Mcp;

/// <summary>What an MCP tools/call returns: the tool's JSON, or an error code and message for the model.</summary>
public sealed record McpToolResult(string Json, bool IsError);
