using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Global;

[Access(AccessKind.Authenticated)]
public sealed record RunGlobalJiraSyncCommand(Guid Id) : ICommand<int>;

public sealed class RunGlobalJiraSyncCommandHandler(IWriteSession db, IntegrationsAdmin admin, IClock clock) : ICommandHandler<RunGlobalJiraSyncCommand, int>
{
    public async ValueTask<int> Handle(RunGlobalJiraSyncCommand c, CancellationToken ct)
    {
        await admin.RequireAsync(ct);
        if (await db.GlobalGetAsync(c.Id, ct) is null) throw SaveGlobalJiraConnectionCommandHandler.NotFound();
        return await db.GlobalRequestRunAsync(c.Id, clock.UtcNow, ct) ?? 0;
    }
}
