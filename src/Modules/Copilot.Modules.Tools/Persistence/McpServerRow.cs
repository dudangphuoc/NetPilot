namespace Copilot.Modules.Tools.Persistence;

public sealed record McpServerRow(Guid Id, string Name, string Url, string? AuthHint, DateTimeOffset UpdatedAt);
