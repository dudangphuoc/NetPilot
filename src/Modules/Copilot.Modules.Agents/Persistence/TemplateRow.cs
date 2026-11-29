namespace Copilot.Modules.Agents.Persistence;

public sealed record TemplateRow(string Key, int Version, string Body, DateTimeOffset CreatedAt);
