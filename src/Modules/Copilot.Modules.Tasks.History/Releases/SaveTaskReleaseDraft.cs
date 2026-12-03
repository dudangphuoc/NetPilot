using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.History.Releases;

[RequiresPermission("tasks.write")]
public sealed record SaveTaskReleaseDraftCommand(Guid WorkspaceId, Guid? ProjectId, string Version, string Title, string Body, string ManualNotes,
    DateTimeOffset? From, DateTimeOffset? To) : ICommand<ReleaseRow>;

public sealed class SaveTaskReleaseDraftCommandHandler(ReleaseCollector collector, ReleaseDrafts drafts, TaskPolicies policies)
    : ICommandHandler<SaveTaskReleaseDraftCommand, ReleaseRow>
{
    public async ValueTask<ReleaseRow> Handle(SaveTaskReleaseDraftCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.History, ct);
        var collected = await collector.CollectAsync(c.WorkspaceId, c.ProjectId, c.From, c.To, c.Version, ct);
        return await drafts.SaveAsync(new ReleaseDraftInput(c.WorkspaceId, c.ProjectId, c.Version, c.Title, c.Body, c.ManualNotes), collected, ct);
    }
}
