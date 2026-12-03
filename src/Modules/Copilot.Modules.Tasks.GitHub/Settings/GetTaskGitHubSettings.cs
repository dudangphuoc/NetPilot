using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;
using Copilot.Cqrs;
using Copilot.Data;

namespace Copilot.Modules.Tasks.GitHub.Settings;

[RequiresPermission("tasks.read")]
public sealed record GetTaskGitHubSettingsQuery(Guid WorkspaceId) : IQuery<TaskGitHubSettings>;

public sealed class GetTaskGitHubSettingsQueryHandler(IReadSession db, TaskPolicies policies, WorkspaceSettingsStore settings) : IQueryHandler<GetTaskGitHubSettingsQuery, TaskGitHubSettings>
{
    public async ValueTask<TaskGitHubSettings> Handle(GetTaskGitHubSettingsQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.GitHub, ct);
        return TaskGitHubSettings.Of(await settings.GetAsync(db, q.WorkspaceId, ct));
    }
}
