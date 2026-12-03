using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.History.Releases;

public sealed class ReleaseDocuments(IWriteSession db, ICurrentUser user, IClock clock)
{
    public const int MaxBody = 200_000;

    public async Task<ReleaseDocumentRow> SaveAsync(Guid workspaceId, Guid releaseId, string kind, string body, string draftSource, CancellationToken ct)
    {
        var text = body.Trim();
        if (text.Length > MaxBody) throw new ValidationException(new Dictionary<string, string> { ["body"] = "At most 200 000 characters" });
        var release = await db.LockReleaseAsync(workspaceId, releaseId, ct) ?? throw new NotFoundException("TASKS_RELEASE_NOT_FOUND", "No such release");
        if (release.Status != "draft") throw Frozen();
        return await db.UpsertReleaseDocumentAsync(Ids.New(), workspaceId, releaseId, ReleaseDocumentKind.Require(kind), text, draftSource, user.RequireUser(),
            clock.UtcNow, ct) ?? throw new NotFoundException("TASKS_RELEASE_NOT_FOUND", "No such release");
    }

    public static PreconditionException Frozen() =>
        new("TASKS_RELEASE_PUBLISHED", "A published release is immutable; save a new draft of the same version to revise it");
}
