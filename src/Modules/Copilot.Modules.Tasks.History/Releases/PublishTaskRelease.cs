using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.History.Timeline;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.admin")]
public sealed record PublishTaskReleaseCommand(Guid WorkspaceId, Guid Id) : ICommand<ReleaseRow>;

public sealed class PublishTaskReleaseCommandHandler(IWriteSession db, ICurrentUser user, TaskPolicies policies, IClock clock)
    : ICommandHandler<PublishTaskReleaseCommand, ReleaseRow>
{
    public async ValueTask<ReleaseRow> Handle(PublishTaskReleaseCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.History, ct);
        var draft = await db.LockReleaseAsync(c.WorkspaceId, c.Id, ct) ?? throw new NotFoundException("TASKS_RELEASE_NOT_FOUND", "No such release");
        if (draft.Status != "draft")
            throw new PreconditionException("TASKS_RELEASE_PUBLISHED", "A published release is immutable; save a new draft of the same version to revise it");
        if (draft.Body.Length == 0) throw new ValidationException(new Dictionary<string, string> { ["body"] = "Write the release notes before publishing" });
        var (userId, now) = (user.RequireUser(), clock.UtcNow);
        var revision = await db.PublishReleaseAsync(c.WorkspaceId, draft.Id, userId, now, ct) ?? throw new ConcurrencyConflictException();
        var person = await db.FindPersonByUserAsync(c.WorkspaceId, userId, ct);
        await db.InsertEntryAsync(Ids.New(), c.WorkspaceId, draft.ProjectId, null, HistoryKinds.Release,
            HistoryJson.Of(new ReleaseTimelineRef(draft.Id, draft.Version, revision)),
            $"Release **{draft.Version}** (revision {revision}) published: {draft.Title}", person, userId, now, false, ct);
        return await db.GetReleaseAsync(c.WorkspaceId, draft.Id, ct) ?? throw new NotFoundException("TASKS_RELEASE_NOT_FOUND", "No such release");
    }
}
