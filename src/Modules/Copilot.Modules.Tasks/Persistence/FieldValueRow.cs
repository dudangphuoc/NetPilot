namespace Copilot.Modules.Tasks.Persistence;

public sealed record FieldValueRow(Guid ItemId, Guid FieldId, string? TextValue, decimal? NumberValue, DateOnly? DateValue, Guid? OptionId);
