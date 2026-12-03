using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Quality.Metrics;
using Copilot.Modules.Tasks.Quality.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Quality.Snapshots;

[RequiresPermission("tasks.read")]
public sealed record ListTaskQualityQuery(Guid WorkspaceId, Guid? PersonId, DateOnly? FromMonth, DateOnly? ToMonth) : IQuery<TaskQualityList>;

public sealed class ListTaskQualityQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth, TaskPolicies policies, IClock clock)
    : IQueryHandler<ListTaskQualityQuery, TaskQualityList>
{
    public const string ReadAll = "tasks.quality.read";

    public async ValueTask<TaskQualityList> Handle(ListTaskQualityQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Quality, ct);
        var all = await auth.HasAsync(q.WorkspaceId, ReadAll, ct);
        var own = user.UserId is { } userId ? await db.FindPersonByUserAsync(q.WorkspaceId, userId, ct) : null;
        var person = q.PersonId;
        if (!all)
        {
            if (person is { } asked && asked != own)
                throw new ForbiddenException("TASKS_QUALITY_OWN_ONLY", $"Reading another person's quality metrics needs {ReadAll}");
            if (own is null) return new(false, null, []);
            person = own;
        }
        var to = QualityMonths.Of(q.ToMonth ?? DateOnly.FromDateTime(clock.UtcNow.UtcDateTime));
        var from = QualityMonths.Of(q.FromMonth ?? to.AddMonths(-QualityMonths.RetainedMonths));
        if (from > to) throw new ValidationException(new Dictionary<string, string> { ["from_month"] = "Must not be after to_month" });
        return new(all, own, await db.ListSnapshotsAsync(q.WorkspaceId, person, from, to, 5000, ct));
    }
}
