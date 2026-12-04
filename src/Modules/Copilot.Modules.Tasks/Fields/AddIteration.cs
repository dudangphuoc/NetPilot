using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Sprints;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Fields;

[Access(AccessKind.Authenticated)]
public sealed record AddIterationCommand(Guid ProjectId, Guid FieldId, int? DurationDays) : ICommand<SprintRow>;

public sealed class AddIterationCommandHandler(IWriteSession db, IClock clock, ProjectAccess access, TaskNotifier notifier) : ICommandHandler<AddIterationCommand, SprintRow>
{
    public async ValueTask<SprintRow> Handle(AddIterationCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Write, ct);
        var field = await FieldRules.RequireAsync(db, project, c.FieldId, ct);
        if (field.Kind != FieldKinds.Iteration) throw FieldRules.Invalid("field_id", "Not an iteration field");
        if (c.DurationDays is < 1 or > 365) throw FieldRules.Invalid("duration_days", "1–365 days");
        var tail = await db.FieldIterationTailAsync(project.WorkspaceId, field.Id, ct);
        var days = c.DurationDays ?? tail?.LastDuration ?? 14;
        var start = tail?.LastEndsOn is { } last ? last.AddDays(1) : Monday(DateOnly.FromDateTime(clock.UtcNow.UtcDateTime));
        var id = Ids.New();
        await db.InsertSprintAsync(id, project.WorkspaceId, project.Id, $"Iteration {(tail?.Count ?? 0) + 1}", start, start.AddDays(days - 1),
            SprintRules.Planned, clock.UtcNow, field.Id, days, ct);
        await notifier.NotifyAsync(db, project.WorkspaceId.ToString(), "", "field", ct);
        return await db.GetSprintAsync(project.WorkspaceId, id, ct) ?? throw SprintRules.NotFound();
    }

    private static DateOnly Monday(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
}
