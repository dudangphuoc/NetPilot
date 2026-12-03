using Copilot.Modules.Tasks.Fields;

namespace Copilot.Modules.Tasks.Views;

public sealed record ViewPlan(string GroupKind, Guid? GroupFieldId, bool RoadmapIteration, Guid? StartFieldId, Guid? TargetFieldId, string Sort, bool Desc)
{
    public const string None = "none";
    public const string Assignee = "assignee";

    public static ViewPlan Of(string layout, ViewConfig config, List<ProjectFieldView> fields)
    {
        var (sort, desc) = SortOf(config.Sort);
        var board = layout == ViewLayouts.Board;
        var groupRef = board ? config.ColumnField ?? fields.FirstOrDefault(f => f.Field.Kind == FieldKinds.Status)?.Field.Id.ToString() : config.GroupBy;
        var (kind, groupField) = Group(groupRef, fields, board ? "column_field" : "group_by");
        var (iteration, start, target) = layout == ViewLayouts.Roadmap ? Roadmap(config, fields) : (false, null, null);
        return new(kind, groupField, iteration, start, target, sort, desc);
    }

    private static (string Sort, bool Desc) SortOf(string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort)) return ("created", false);
        var s = sort.Trim().ToLowerInvariant();
        var desc = s.StartsWith('-');
        var name = desc ? s[1..] : s;
        return name is "created" or "updated" or "title" or "key" ? (name, desc) : throw ViewRules.Invalid("sort", "created, updated, title or key, optionally with a leading -");
    }

    private static (string Kind, Guid? FieldId) Group(string? reference, List<ProjectFieldView> fields, string name)
    {
        if (string.IsNullOrWhiteSpace(reference)) return (None, null);
        if (reference.Trim().Equals(Assignee, StringComparison.OrdinalIgnoreCase)) return (Assignee, null);
        var field = Find(reference, fields, name)!;
        return field.Kind switch
        {
            FieldKinds.Status => ("status", field.Id),
            FieldKinds.SingleSelect => ("option", field.Id),
            FieldKinds.Iteration => ("iteration", field.Id),
            _ => throw ViewRules.Invalid(name, "A status, single select or iteration field, or assignee"),
        };
    }

    private static (bool Iteration, Guid? Start, Guid? Target) Roadmap(ViewConfig config, List<ProjectFieldView> fields)
    {
        var start = Find(config.StartField, fields, "start_field");
        var target = Find(config.TargetField, fields, "target_field");
        if (start is null && target is null) return (fields.Any(f => f.Field.Kind == FieldKinds.Iteration), null, null);
        if (start?.Kind == FieldKinds.Iteration) return (true, null, null);
        if (start is not null && start.Kind != FieldKinds.Date) throw ViewRules.Invalid("start_field", "A date or iteration field");
        if (target is not null && target.Kind != FieldKinds.Date) throw ViewRules.Invalid("target_field", "A date field");
        return (false, start?.Id, target?.Id);
    }

    private static Persistence.FieldRow? Find(string? reference, List<ProjectFieldView> fields, string name)
    {
        if (string.IsNullOrWhiteSpace(reference)) return null;
        return Guid.TryParse(reference.Trim(), out var id) && fields.FirstOrDefault(f => f.Field.Id == id) is { } found
            ? found.Field
            : throw ViewRules.Invalid(name, "No such field in this project");
    }
}
