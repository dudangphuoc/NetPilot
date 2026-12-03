using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Bot;

[Access(AccessKind.Authenticated)]
public sealed record RunProjectBotCommand(Guid ProjectId, string Kind) : ICommand<BotRunRow>;

public sealed class RunProjectBotCommandHandler(IWriteSession db, ICurrentUser user, ProjectAccess access, BotRuns runs, BotRunner runner, IAfterCommit afterCommit)
    : ICommandHandler<RunProjectBotCommand, BotRunRow>
{
    public async ValueTask<BotRunRow> Handle(RunProjectBotCommand c, CancellationToken ct)
    {
        var kind = BotKinds.Require(c.Kind);
        var p = await access.RequireAsync(c.ProjectId, ProjectRole.Write, ct);
        if (p.ClosedAt is not null) throw new PreconditionException("TASKS_PROJECT_CLOSED", "The project is closed");
        var id = await runs.CreateAsync(p.WorkspaceId, p.Id, null, kind, BotRuns.Manual, user.UserId, ct);
        afterCommit.Enqueue("tasks-bot:" + id, token => runner.ExecuteAsync(p.WorkspaceId, id, token));
        return await db.BotRunGetAsync(p.WorkspaceId, id, ct) ?? throw ProjectAccess.NotFound();
    }
}
