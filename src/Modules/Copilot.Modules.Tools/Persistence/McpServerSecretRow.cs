namespace Copilot.Modules.Tools.Persistence;

/// <summary>An MCP server with its sealed Authorization value, for connecting.</summary>
public sealed record McpServerSecretRow(Guid Id, string Name, string Url, byte[]? AuthSecret, int? KeyVersion, DateTimeOffset UpdatedAt);
