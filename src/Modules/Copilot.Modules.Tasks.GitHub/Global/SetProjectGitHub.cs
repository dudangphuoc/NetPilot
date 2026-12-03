using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Global;

[Access(AccessKind.Authenticated)]
public sealed record SetProjectGitHubCommand(Guid ProjectId, Guid GlobalConnectionId) : ICommand<bool>;

public sealed class SetProjectGitHubCommandHandler(IWriteSession db, ProjectAccess access, ICurrentUser user, IClock clock, GitHubAppAuth auth)
    : ICommandHandler<SetProjectGitHubCommand, bool>
{
    public async ValueTask<bool> Handle(SetProjectGitHubCommand c, CancellationToken ct)
    {
        var p = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        if (await db.GlobalGetAsync(c.GlobalConnectionId, ct) is null)
            throw new InvalidArgumentException("TASKS_GITHUB_CONNECTION_NOT_FOUND", "No such GitHub connection",
                new Dictionary<string, string> { ["global_connection_id"] = "Pick a GitHub connection of the instance" });
        await db.BindingSetAsync(p.WorkspaceId, c.GlobalConnectionId, user.UserId, clock.UtcNow, ct);
        auth.Forget(p.WorkspaceId);
        return true;
    }
}
