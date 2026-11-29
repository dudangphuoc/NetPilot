using Microsoft.Extensions.Configuration;

namespace Copilot.Modules.Runs.Mcp;

public sealed record McpOptions(IReadOnlyList<string> Tools, int ToolTimeoutSeconds, int ApprovalWaitSeconds = 110)
{
    public static McpOptions From(IConfiguration c) => new(
        (c["Mcp:Tools"] ?? "*").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        int.TryParse(c["Mcp:ToolTimeoutSeconds"], out var t) ? t : 120,
        int.TryParse(c["Mcp:ApprovalWaitSeconds"], out var w) ? w : 110);
}
