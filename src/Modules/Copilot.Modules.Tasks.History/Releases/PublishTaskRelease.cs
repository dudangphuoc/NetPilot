using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.History.Timeline;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.admin")]
public sealed record PublishTaskReleaseCommand(Guid WorkspaceId, Guid Id) : ICommand<ReleaseRow>;

public sealed class PublishTaskReleaseCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access)
    : ICommandHandler<PublishTaskReleaseCommand, ReleaseRow>
{
    public async ValueTask<ReleaseRow> Handle(PublishTaskReleaseCommand c, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Admin, ct);
        var draft = await db.LockReleaseAsync(c.WorkspaceId, c.Id, ct) ?? throw new NotFoundException("TASKS_RELEASE_NOT_FOUND", "No such release");
        if (draft.Status != "draft") throw ReleaseDocuments.Frozen();
        var (userId, now) = (user.RequireUser(), clock.UtcNow);
        var body = await BodyAsync(c.WorkspaceId, draft, now, ct);
        if (body.Length == 0) throw new ValidationException(new Dictionary<string, string> { ["body"] = "Write the release notes before publishing" });
        var revision = await db.PublishReleaseAsync(c.WorkspaceId, draft.Id, userId, now, ct) ?? throw new ConcurrencyConflictException();
        var person = await db.FindPersonByUserAsync(c.WorkspaceId, userId, ct);
        await db.InsertEntryAsync(Ids.New(), c.WorkspaceId, draft.ProjectId, null, HistoryKinds.Release,
            HistoryJson.Of(new ReleaseTimelineRef(draft.Id, draft.Version, revision)),
            $"Release **{draft.Version}** (revision {revision}) published: {draft.Title}", person, userId, now, false, ct);
        return await db.GetReleaseAsync(c.WorkspaceId, draft.Id, ct) ?? throw new NotFoundException("TASKS_RELEASE_NOT_FOUND", "No such release");
    }

    private async Task<string> BodyAsync(Guid workspaceId, ReleaseRow draft, DateTimeOffset now, CancellationToken ct)
    {
        var documents = await db.ListReleaseDocumentsAsync(workspaceId, draft.Id, ct);
        var empty = documents.Where(d => d.Body.Length == 0).Select(d => d.Kind).ToList();
        if (empty.Count > 0)
            throw new ValidationException(new Dictionary<string, string> { ["documents"] = $"Write these documents before publishing: {string.Join(", ", empty)}" });
        if (documents.FirstOrDefault(d => d.Kind == ReleaseDocumentKind.Changes) is not { } changes || changes.Body == draft.Body) return draft.Body;
        await db.SetReleaseDraftBodyAsync(workspaceId, draft.Id, changes.Body, now, ct);
        return changes.Body;
    }
}
