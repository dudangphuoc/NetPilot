using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Quality.Metrics;
using Copilot.Modules.Tasks.Quality.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Quality.Snapshots;

public sealed class QualityReader(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth, IClock clock)
{
    public const string ReadAll = "tasks.quality.read";
    public const int MaxSnapshots = 5000;

    public async Task<TaskQualityList> ReadAsync(Guid workspaceId, Guid? personId, DateOnly? fromMonth, DateOnly? toMonth, CancellationToken ct)
    {
        var all = await auth.HasAsync(workspaceId, ReadAll, ct);
        var own = user.UserId is { } userId ? await db.FindPersonByUserAsync(workspaceId, userId, ct) : null;
        var person = personId;
        if (!all)
        {
            if (person is { } asked && asked != own)
                throw new ForbiddenException("TASKS_QUALITY_OWN_ONLY", $"Reading another person's quality metrics needs {ReadAll}");
            if (own is null) return new(false, null, []);
            person = own;
        }
        var (from, to) = Months(fromMonth, toMonth);
        var rows = await db.ListSnapshotsAsync(workspaceId, person, from, to, MaxSnapshots + 1, ct);
        var truncated = rows.Count > MaxSnapshots;
        if (truncated) rows.RemoveRange(MaxSnapshots, rows.Count - MaxSnapshots);
        return new(all, own, rows, truncated);
    }

    public (DateOnly From, DateOnly To) Months(DateOnly? fromMonth, DateOnly? toMonth)
    {
        var to = QualityMonths.Of(toMonth ?? DateOnly.FromDateTime(clock.UtcNow.UtcDateTime));
        var from = QualityMonths.Of(fromMonth ?? to.AddMonths(-QualityMonths.RetainedMonths));
        if (from > to) throw new ValidationException(new Dictionary<string, string> { ["from_month"] = "Must not be after to_month" });
        return (from, to);
    }
}
