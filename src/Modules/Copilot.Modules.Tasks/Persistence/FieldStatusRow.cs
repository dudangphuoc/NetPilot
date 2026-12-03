namespace Copilot.Modules.Tasks.Persistence;

public sealed record FieldStatusRow(bool HasOptions, string? Name, string? Category, string? FirstName, string? FirstCategory);
