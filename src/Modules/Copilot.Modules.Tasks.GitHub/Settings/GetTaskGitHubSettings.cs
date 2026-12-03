using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Cqrs;
using Copilot.Data;

namespace Copilot.Modules.Tasks.GitHub.Settings;

[RequiresPermission("tasks.read")]
public sealed record GetTaskGitHubSettingsQuery(Guid WorkspaceId) : IQuery<TaskGitHubSettings>;

public sealed class GetTaskGitHubSettingsQueryHandler(IReadSession db, WorkspaceSettingsStore settings, ProjectAccess access) : IQueryHandler<GetTaskGitHubSettingsQuery, TaskGitHubSettings>
{
    public async ValueTask<TaskGitHubSettings> Handle(GetTaskGitHubSettingsQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Read, ct);
        return TaskGitHubSettings.Of(await settings.GetAsync(db, q.WorkspaceId, ct));
    }
}
