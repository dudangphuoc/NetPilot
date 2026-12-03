namespace Copilot.Modules.Tasks.Fields;

public sealed record FieldValueInput(string? Text, decimal? Number, DateOnly? Date, Guid? OptionId)
{
    public bool IsEmpty => Text is null && Number is null && Date is null && OptionId is null;
}
