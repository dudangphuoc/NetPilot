using Copilot.Data;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Insights;

public sealed class ProjectInsights(IReadSession db, IClock clock)
{
    public const int MaxDays = 366;

    public async Task<List<InsightBurnupRow>> BurnupAsync(ProjectDetailRow project, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var last = to ?? DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var created = DateOnly.FromDateTime(project.CreatedAt.UtcDateTime);
        var first = from ?? (created > last.AddDays(1 - MaxDays) ? created : last.AddDays(1 - MaxDays));
        if (first > last) first = last;
        if (last.DayNumber - first.DayNumber >= MaxDays) throw FieldRules.Invalid("from", $"At most {MaxDays} days");
        return await db.InsightBurnupAsync(project.WorkspaceId, project.Id, first, last, ct);
    }

    public Task<List<InsightIterationRow>> IterationsAsync(ProjectDetailRow project, Guid? iterationId, CancellationToken ct) =>
        db.InsightIterationsAsync(project.WorkspaceId, project.Id, iterationId, ct);

    public async Task<List<InsightBreakdownRow>> BreakdownAsync(ProjectDetailRow project, string? groupBy, CancellationToken ct)
    {
        var group = await ResolveAsync(project, groupBy, ct);
        return await db.InsightBreakdownAsync(project.WorkspaceId, project.Id, group.Kind, group.FieldId, ct);
    }

    private async Task<InsightGroup> ResolveAsync(ProjectDetailRow project, string? groupBy, CancellationToken ct)
    {
        var value = (groupBy ?? "").Trim();
        if (value.Length == 0 || value == InsightGroup.Status) return new(InsightGroup.Status, null);
        if (value == InsightGroup.Assignee) return new(InsightGroup.Assignee, null);
        if (!Guid.TryParse(value, out var fieldId)) throw Unsupported();
        var field = await FieldRules.RequireAsync(db, project, fieldId, ct);
        return field.Kind switch
        {
            FieldKinds.Status => new(InsightGroup.Status, null),
            FieldKinds.SingleSelect => new(InsightGroup.Option, field.Id),
            FieldKinds.Iteration => new(InsightGroup.Iteration, null),
            FieldKinds.Builtin when field.Name == "Assignees" => new(InsightGroup.Assignee, null),
            _ => throw Unsupported(),
        };
    }

    private static Exception Unsupported() =>
        FieldRules.Invalid("group_by", "status, assignee, or the id of a status, single select, iteration or Assignees field");
}
