using System.Globalization;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Fields;

namespace Copilot.Modules.Tasks.Plugin;

public static class TaskToolFieldValues
{
    public static ProjectFieldView Find(List<ProjectFieldView> fields, string field)
    {
        var key = field.Trim();
        return fields.FirstOrDefault(f => f.Field.Id.ToString() == key || string.Equals(f.Field.Name, key, StringComparison.OrdinalIgnoreCase))
            ?? throw Invalid("field", $"No field '{key}'; call project_fields for the list");
    }

    public static FieldValueInput Parse(ProjectFieldView field, string value)
    {
        var v = value.Trim();
        if (v.Length == 0) return new(null, null, null, null);
        return field.Field.Kind switch
        {
            FieldKinds.Status or FieldKinds.SingleSelect => new(null, null, null, Option(field, v)),
            FieldKinds.Iteration => new(null, null, null, TaskToolRunner.Id(v, "value")),
            FieldKinds.Number => decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var n)
                ? new(null, n, null, null) : throw Invalid("value", "Expected a number"),
            FieldKinds.Date => DateOnly.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                ? new(null, null, d, null) : throw Invalid("value", "Expected a date yyyy-MM-dd"),
            _ => new(v, null, null, null),
        };
    }

    private static Guid Option(ProjectFieldView field, string v) =>
        field.Options.FirstOrDefault(o => o.Id.ToString() == v || string.Equals(o.Name, v, StringComparison.OrdinalIgnoreCase))?.Id
        ?? throw Invalid("value", $"'{v}' is not an option of {field.Field.Name}: {string.Join(", ", field.Options.Select(o => o.Name))}");

    private static ValidationException Invalid(string key, string message) => new(new Dictionary<string, string> { [key] = message });
}
