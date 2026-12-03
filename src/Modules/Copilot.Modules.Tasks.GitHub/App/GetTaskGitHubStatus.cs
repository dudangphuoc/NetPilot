using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.App;

[Access(AccessKind.Authenticated)]
public sealed record GetTaskGitHubStatusQuery : IQuery<TaskGitHubStatus>;

public sealed class GetTaskGitHubStatusQueryHandler(IReadSession db, ICurrentUser user)
    : IQueryHandler<GetTaskGitHubStatusQuery, TaskGitHubStatus>
{
    public async ValueTask<TaskGitHubStatus> Handle(GetTaskGitHubStatusQuery q, CancellationToken ct)
    {
        var userId = user.RequireUser();
        var app = await db.GetAppSettingsAsync(ct);
        var token = await db.GetUserTokenAsync(userId, ct);
        return new(app is { AppId.Length: > 0, ClientId.Length: > 0 }, app is not null, app?.UpdatedAt, token?.Login, app?.AppId ?? "", app?.ClientId ?? "",
            app?.ClientSecret is not null);
    }
}
