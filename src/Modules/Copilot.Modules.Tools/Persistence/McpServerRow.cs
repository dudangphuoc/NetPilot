namespace Copilot.Modules.Tools.Persistence;

/// <summary>An MCP server as the API shows it (auth hint only).</summary>
public sealed record McpServerRow(Guid Id, string Name, string Url, string? AuthHint, DateTimeOffset UpdatedAt);
