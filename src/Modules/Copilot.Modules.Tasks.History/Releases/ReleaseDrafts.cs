using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.History.Releases;

public sealed class ReleaseDrafts(IWriteSession db, ICurrentUser user, IClock clock)
{
    public async Task<ReleaseRow> SaveAsync(ReleaseDraftInput input, ReleaseCollection collected, CancellationToken ct)
    {
        var version = ReleaseVersions.Require(input.Version);
        var title = string.IsNullOrWhiteSpace(input.Title) ? $"Release {version}" : input.Title.Trim();
        var errors = new Dictionary<string, string>();
        if (title.Length > 300) errors["title"] = "At most 300 characters";
        if (input.Body.Length > 200_000) errors["body"] = "At most 200 000 characters";
        if (input.ManualNotes.Length > 50_000) errors["manual_notes"] = "At most 50 000 characters";
        if (errors.Count > 0) throw new ValidationException(errors);
        var id = await db.UpsertReleaseDraftAsync(Ids.New(), input.WorkspaceId, input.ProjectId, version, title, input.Body.Trim(),
            HistoryJson.Of(collected.PullRequests), HistoryJson.Of(collected.Tasks), input.ManualNotes.Trim(), collected.From, collected.To, user.RequireUser(),
            clock.UtcNow, ct);
        return await db.GetReleaseAsync(input.WorkspaceId, id, ct) ?? throw new NotFoundException("TASKS_RELEASE_NOT_FOUND", "No such release");
    }
}
