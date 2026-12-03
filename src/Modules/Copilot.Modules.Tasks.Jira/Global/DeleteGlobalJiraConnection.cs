using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;

namespace Copilot.Modules.Tasks.Jira.Global;

[Access(AccessKind.Authenticated)]
public sealed record DeleteGlobalJiraConnectionCommand(Guid Id) : ICommand<bool>;

public sealed class DeleteGlobalJiraConnectionCommandHandler(IWriteSession db, IntegrationsAdmin admin) : ICommandHandler<DeleteGlobalJiraConnectionCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteGlobalJiraConnectionCommand c, CancellationToken ct)
    {
        await admin.RequireAsync(ct);
        if (await db.GlobalGetAsync(c.Id, ct) is null) throw SaveGlobalJiraConnectionCommandHandler.NotFound();
        return await db.GlobalDeleteAsync(c.Id, ct) is not null ? true
            : throw new ConflictException("TASKS_JIRA_CONNECTION_IN_USE", "Projects still use this Jira connection; pick another one in those projects first");
    }
}
