using Copilot.Data;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Sprints;
using Copilot.Modules.Tasks.Views;
using Copilot.Modules.Tasks.Workflows;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Templates;

public sealed class ProjectTemplateApplier(IWriteSession db, IClock clock)
{
    public async Task ApplyAsync(ProjectDetailRow project, ProjectTemplate template, CancellationToken ct)
    {
        var options = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        Guid? status = null;
        if (template.Fields.Length > 0)
        {
            foreach (var name in ProjectTemplates.Leading) await InsertAsync(project, new(name, FieldKinds.Builtin, []), options, ct);
            foreach (var field in template.Fields)
            {
                var id = await InsertAsync(project, field, options, ct);
                if (field.Kind == FieldKinds.Status) status = id;
            }
            foreach (var name in ProjectTemplates.Trailing) await InsertAsync(project, new(name, FieldKinds.Builtin, []), options, ct);
            await InsertAsync(project, new(ProjectTemplates.SubIssues, FieldKinds.SubIssuesProgress, []), options, ct);
        }
        await ViewsAsync(project, template.Views, ct);
        foreach (var w in template.Workflows)
            await db.WorkflowUpsertAsync(Ids.New(), project.WorkspaceId, project.Id, w.Trigger, status!.Value, options[w.Option], true, clock.UtcNow, ct);
    }

    private async Task<Guid> InsertAsync(ProjectDetailRow project, TemplateField field, Dictionary<string, Guid> options, CancellationToken ct)
    {
        var id = Ids.New();
        var settings = field.Kind == FieldKinds.Iteration ? $$"""{"duration_days":{{ProjectTemplates.IterationDays}}}""" : "{}";
        await db.FieldInsertAsync(id, project.WorkspaceId, project.Id, field.Name, field.Kind, settings, clock.UtcNow, ct);
        if (field.Options.Length > 0)
        {
            Guid[] ids = [.. field.Options.Select(_ => Ids.New())];
            await db.FieldOptionsReplaceAsync(project.WorkspaceId, id, ids, [.. field.Options.Select(o => o.Name)], [.. field.Options.Select(o => o.Color)],
                [.. field.Options.Select(o => o.Category)], ct);
            if (field.Kind == FieldKinds.Status) for (var i = 0; i < ids.Length; i++) options[field.Options[i].Name] = ids[i];
        }
        if (field.Kind == FieldKinds.Iteration) await IterationsAsync(project, id, ct);
        return id;
    }

    private async Task IterationsAsync(ProjectDetailRow project, Guid fieldId, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var start = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        for (var i = 0; i < ProjectTemplates.FirstIterations; i++)
        {
            var from = start.AddDays(i * ProjectTemplates.IterationDays);
            await db.InsertSprintAsync(Ids.New(), project.WorkspaceId, project.Id, $"Iteration {i + 1}", from, from.AddDays(ProjectTemplates.IterationDays - 1),
                SprintRules.Planned, clock.UtcNow, fieldId, ProjectTemplates.IterationDays, ct);
        }
    }

    private async Task ViewsAsync(ProjectDetailRow project, TemplateView[] views, CancellationToken ct)
    {
        var fields = await ProjectFieldsReader.ListAsync(db, project, ct);
        string? IdOf(string? name) => name is null ? null : fields.Single(f => f.Field.Name == name).Field.Id.ToString();
        foreach (var v in views)
        {
            var config = ViewRules.Normalize(v.Layout, new ViewConfig(v.Filter, StartField: IdOf(v.StartField), TargetField: IdOf(v.TargetField)), fields);
            await db.ViewInsertAsync(Ids.New(), project.WorkspaceId, project.Id, v.Name, v.Layout, ViewJsonContext.Write(config), project.CreatedBy, clock.UtcNow, ct);
        }
    }
}
