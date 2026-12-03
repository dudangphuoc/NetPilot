using System.Globalization;
using Copilot.Modules.Tasks.Fields;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public static class TaskFieldProto
{
    public static V1.ProjectField From(ProjectFieldView v)
    {
        var field = new V1.ProjectField
        {
            Id = v.Field.Id.ToString(), ProjectId = v.Field.ProjectId.ToString(), Name = v.Field.Name, Kind = v.Field.Kind, Position = v.Field.Position,
            SettingsJson = v.Field.Settings,
        };
        field.Options.AddRange(v.Options.Select(o => new V1.ProjectFieldOption
        {
            Id = o.Id.ToString(), Name = o.Name, Color = o.Color, Category = o.Category ?? "", Position = o.Position,
        }));
        return field;
    }

    public static FieldValueInput Input(V1.TaskItemFieldValue? v) => v is null
        ? new(null, null, null, null)
        : new(v.HasTextValue ? v.TextValue : null, v.HasNumberValue ? (decimal)v.NumberValue : null,
            v.HasDateValue ? DateOnly.TryParseExact(v.DateValue, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d
                : throw new Copilot.Cqrs.InvalidArgumentException("VALIDATION_FAILED", "date_value must be YYYY-MM-DD") : null,
            v.HasOptionId ? ProtoIds.ParseOptional(v.OptionId, "option_id") : null);

    public static V1.TaskItem Enrich(V1.TaskItem item, Guid id, ItemFieldData data)
    {
        foreach (var v in data.Values.Where(v => v.ItemId == id))
        {
            var value = new V1.TaskItemFieldValue { FieldId = v.FieldId.ToString() };
            if (v.TextValue is { } t) value.TextValue = t;
            if (v.NumberValue is { } n) value.NumberValue = (double)n;
            if (v.DateValue is { } d) value.DateValue = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (v.OptionId is { } o) value.OptionId = o.ToString();
            item.FieldValues.Add(value);
        }
        var sub = data.SubIssues.FirstOrDefault(s => s.ItemId == id);
        item.ParentId = sub?.ParentId?.ToString() ?? "";
        item.SubIssues = new V1.TaskSubIssues { Done = sub?.Done ?? 0, Total = sub?.Total ?? 0 };
        return item;
    }
}
