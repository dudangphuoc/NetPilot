using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.App;

[Access(AccessKind.Authenticated)]
public sealed record GetTaskGitHubStatusQuery : IQuery<TaskGitHubStatus>;

public sealed class GetTaskGitHubStatusQueryHandler(IReadSession db, ICurrentUser user, GitHubAppOptions options)
    : IQueryHandler<GetTaskGitHubStatusQuery, TaskGitHubStatus>
{
    public async ValueTask<TaskGitHubStatus> Handle(GetTaskGitHubStatusQuery q, CancellationToken ct)
    {
        var userId = user.RequireUser();
        var app = await db.GetAppSettingsAsync(ct);
        var token = await db.GetUserTokenAsync(userId, ct);
        return new(options.Available, app is not null, app?.UpdatedAt, token?.Login);
    }
}
