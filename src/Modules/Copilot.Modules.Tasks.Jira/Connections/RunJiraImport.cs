using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Connections;

[RequiresPermission("tasks.write")]
public sealed record RunJiraImportCommand(Guid WorkspaceId, Guid Id) : ICommand<bool>;

public sealed class RunJiraImportCommandHandler(ProjectAccess access, IWriteSession db, IClock clock) : ICommandHandler<RunJiraImportCommand, bool>
{
    public async ValueTask<bool> Handle(RunJiraImportCommand c, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Write, ct);
        return await db.RequestRunAsync(c.WorkspaceId, c.Id, clock.UtcNow, ct) is not null
            ? true
            : throw new NotFoundException("TASKS_JIRA_CONNECTION_NOT_FOUND", "No such Jira connection");
    }
}
