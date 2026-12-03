using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.App;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Login;

[Access(AccessKind.Authenticated)]
public sealed record StartTaskGitHubLoginCommand : ICommand<TaskGitHubLoginStarted>;

public sealed class StartTaskGitHubLoginCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, AppSecretStore secrets, GitHubDeviceFlow flow,
    SecretBox box) : ICommandHandler<StartTaskGitHubLoginCommand, TaskGitHubLoginStarted>
{
    public async ValueTask<TaskGitHubLoginStarted> Handle(StartTaskGitHubLoginCommand c, CancellationToken ct)
    {
        var userId = user.RequireUser();
        var app = await secrets.RequireAsync(db, ct);
        var code = await GitHubCall.RunAsync(() => flow.StartAsync(app.ClientId, ct));
        var id = Ids.New();
        var now = clock.UtcNow;
        var expires = now.AddSeconds(code.ExpiresInSeconds);
        await db.DeleteUserLoginsAsync(userId, id, now, ct);
        await db.InsertUserLoginAsync(id, userId, box.Seal(code.Code, id), box.CurrentVersion, code.IntervalSeconds, now.AddSeconds(code.IntervalSeconds),
            expires, now, ct);
        return new(id, code.UserCode, code.VerificationUri, code.IntervalSeconds, expires);
    }
}
