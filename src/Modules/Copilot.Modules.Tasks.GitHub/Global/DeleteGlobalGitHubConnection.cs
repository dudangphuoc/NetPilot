using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.Global;

[Access(AccessKind.Authenticated)]
public sealed record DeleteGlobalGitHubConnectionCommand(Guid Id) : ICommand<bool>;

public sealed class DeleteGlobalGitHubConnectionCommandHandler(IWriteSession db, IntegrationsAdmin admin)
    : ICommandHandler<DeleteGlobalGitHubConnectionCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteGlobalGitHubConnectionCommand c, CancellationToken ct)
    {
        await admin.RequireAsync(ct);
        if (await db.GlobalGetAsync(c.Id, ct) is null) throw SaveGlobalGitHubConnectionCommandHandler.NotFound();
        return await db.GlobalDeleteAsync(c.Id, ct) is not null ? true
            : throw new ConflictException("TASKS_GITHUB_CONNECTION_IN_USE", "Projects still use this GitHub connection; pick another one in those projects first");
    }
}
