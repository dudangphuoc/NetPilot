using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Fields;

[Access(AccessKind.Authenticated)]
public sealed record SetFieldOptionsCommand(Guid ProjectId, Guid FieldId, List<FieldOptionInput> Options) : ICommand<ProjectFieldView>;

public sealed class SetFieldOptionsCommandHandler(IWriteSession db, ProjectAccess access, TaskNotifier notifier) : ICommandHandler<SetFieldOptionsCommand, ProjectFieldView>
{
    private static readonly string[] Categories = ["todo", "in_progress", "done"];

    public async ValueTask<ProjectFieldView> Handle(SetFieldOptionsCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var field = await FieldRules.RequireAsync(db, project, c.FieldId, ct);
        if (!FieldKinds.HasOptions(field.Kind)) throw FieldRules.Invalid("field_id", "Only status and single select fields have options");
        var options = Clean(c.Options, field.Kind == FieldKinds.Status);
        await db.FieldOptionsReplaceAsync(project.WorkspaceId, field.Id, [.. options.Select(o => o.Id ?? Ids.New())], [.. options.Select(o => o.Name)],
            [.. options.Select(o => o.Color ?? "gray")], [.. options.Select(o => o.Category)], ct);
        await notifier.NotifyAsync(db, project.WorkspaceId.ToString(), "", "field", ct);
        return await ProjectFieldsReader.GetAsync(db, project, field.Id, ct);
    }

    internal static List<FieldOptionInput> Clean(List<FieldOptionInput> input, bool status)
    {
        var options = input.Select(o => o with { Name = (o.Name ?? "").Trim(), Color = o.Color?.Trim() is { Length: > 0 } col ? col : null,
            Category = o.Category?.Trim().ToLowerInvariant() is { Length: > 0 } cat ? cat : null }).ToList();
        if (options.Count is < 1 or > 50) throw FieldRules.Invalid("options", "1–50 options");
        if (options.Any(o => o.Name.Length is < 1 or > 60 || o.Color is { Length: > 20 })) throw FieldRules.Invalid("options", "Names of 1–60 characters, colors of at most 20");
        if (options.Select(o => o.Name.ToLowerInvariant()).Distinct().Count() != options.Count) throw FieldRules.Invalid("options", "Option names must differ");
        if (options.Where(o => o.Id is not null).Select(o => o.Id).Distinct().Count() != options.Count(o => o.Id is not null))
            throw FieldRules.Invalid("options", "Duplicate option id");
        if (status && options.Any(o => o.Category is null || !Categories.Contains(o.Category)))
            throw FieldRules.Invalid("options", "Every status option needs a category: todo, in_progress or done");
        return status ? options : [.. options.Select(o => o with { Category = null })];
    }
}
