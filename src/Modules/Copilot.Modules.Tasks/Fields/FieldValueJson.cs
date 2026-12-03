using System.Globalization;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Fields;

public static class FieldValueJson
{
    public static string? Of(FieldValueRow? v) => v switch
    {
        null => null,
        { OptionId: { } option } => TasksJson.Of(option),
        { NumberValue: { } number } => TasksJson.Of(number),
        { DateValue: { } date } => TasksJson.Of(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
        _ => TasksJson.Of(v.TextValue),
    };
}
