using Copilot.Modules.Tasks.Extensibility;
using Copilot.Cqrs;
using Copilot.Data;

namespace Copilot.Modules.Tasks.GitHub.Settings;

[RequiresPermission("tasks.read")]
public sealed record GetTaskGitHubSettingsQuery(Guid WorkspaceId) : IQuery<TaskGitHubSettings>;

public sealed class GetTaskGitHubSettingsQueryHandler(IReadSession db, WorkspaceSettingsStore settings) : IQueryHandler<GetTaskGitHubSettingsQuery, TaskGitHubSettings>
{
    public async ValueTask<TaskGitHubSettings> Handle(GetTaskGitHubSettingsQuery q, CancellationToken ct)
    {
        return TaskGitHubSettings.Of(await settings.GetAsync(db, q.WorkspaceId, ct));
    }
}
