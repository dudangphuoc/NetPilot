namespace Copilot.Modules.Tasks.Persistence;

public sealed record FieldOptionRow(Guid Id, Guid FieldId, string Name, string Color, string? Category, int Position);
