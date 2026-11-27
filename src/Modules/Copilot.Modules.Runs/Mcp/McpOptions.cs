using Microsoft.Extensions.Configuration;

namespace Copilot.Modules.Runs.Mcp;

/// <summary>Mcp:Tools (patterns of tools offered to MCP clients, default all) and Mcp:ToolTimeoutSeconds.</summary>
public sealed record McpOptions(IReadOnlyList<string> Tools, int ToolTimeoutSeconds)
{
    public static McpOptions From(IConfiguration c) => new(
        (c["Mcp:Tools"] ?? "*").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        int.TryParse(c["Mcp:ToolTimeoutSeconds"], out var t) ? t : 120);
}
