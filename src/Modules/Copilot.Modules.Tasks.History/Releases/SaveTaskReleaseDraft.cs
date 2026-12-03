using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.write")]
public sealed record SaveTaskReleaseDraftCommand(Guid WorkspaceId, Guid? ProjectId, string Version, string Title, string Body, string ManualNotes,
    DateTimeOffset? From, DateTimeOffset? To) : ICommand<ReleaseRow>;

public sealed class SaveTaskReleaseDraftCommandHandler(ReleaseCollector collector, ReleaseDrafts drafts, ProjectAccess access)
    : ICommandHandler<SaveTaskReleaseDraftCommand, ReleaseRow>
{
    public async ValueTask<ReleaseRow> Handle(SaveTaskReleaseDraftCommand c, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Write, ct);
        var collected = await collector.CollectAsync(c.WorkspaceId, c.ProjectId, c.From, c.To, c.Version, ct);
        return await drafts.SaveAsync(new ReleaseDraftInput(c.WorkspaceId, c.ProjectId, c.Version, c.Title, c.Body, c.ManualNotes), collected, ct);
    }
}
