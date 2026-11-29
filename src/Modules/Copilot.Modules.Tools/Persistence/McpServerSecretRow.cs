namespace Copilot.Modules.Tools.Persistence;

public sealed record McpServerSecretRow(Guid Id, string Name, string Url, byte[]? AuthSecret, int? KeyVersion, DateTimeOffset UpdatedAt);
