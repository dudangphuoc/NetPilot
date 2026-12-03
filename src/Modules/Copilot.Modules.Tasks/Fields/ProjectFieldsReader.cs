using Copilot.Data;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Fields;

public static class ProjectFieldsReader
{
    public static async Task<List<ProjectFieldView>> ListAsync(IReadSession db, ProjectDetailRow project, CancellationToken ct)
    {
        var fields = await db.FieldListAsync(project.WorkspaceId, project.Id, ct);
        var options = (await db.FieldOptionsListAsync(project.WorkspaceId, project.Id, ct)).ToLookup(o => o.FieldId);
        return [.. fields.Select(f => new ProjectFieldView(f, [.. options[f.Id]]))];
    }

    public static async Task<ProjectFieldView> GetAsync(IReadSession db, ProjectDetailRow project, Guid fieldId, CancellationToken ct) =>
        (await ListAsync(db, project, ct)).FirstOrDefault(v => v.Field.Id == fieldId) ?? throw FieldRules.NotFound();
}
