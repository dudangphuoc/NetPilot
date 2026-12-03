using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Fields;

public static class FieldRules
{
    public static string Name(string? name)
    {
        var n = (name ?? "").Trim();
        return n.Length is >= 1 and <= 80 ? n : throw Invalid("name", "1–80 characters");
    }

    public static async Task<FieldRow> RequireAsync(IReadSession db, ProjectDetailRow project, Guid fieldId, CancellationToken ct)
    {
        var field = await db.FieldGetAsync(project.WorkspaceId, fieldId, ct);
        return field is not null && field.ProjectId == project.Id ? field : throw NotFound();
    }

    public static async Task RequireFreeNameAsync(IReadSession db, ProjectDetailRow project, string name, Guid id, CancellationToken ct)
    {
        if (await db.FieldNameTakenAsync(project.WorkspaceId, project.Id, name, id, ct)) throw Invalid("name", "Another field has this name");
    }

    public static ValidationException Invalid(string field, string message) => new(new Dictionary<string, string> { [field] = message });

    public static NotFoundException NotFound() => new("TASKS_FIELD_NOT_FOUND", "No such field");
}
