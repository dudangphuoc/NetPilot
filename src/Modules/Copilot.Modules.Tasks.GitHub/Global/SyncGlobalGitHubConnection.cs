using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Global;

[Access(AccessKind.Authenticated)]
public sealed record SyncGlobalGitHubConnectionCommand(Guid Id) : ICommand<int>;

public sealed class SyncGlobalGitHubConnectionCommandHandler(IWriteSession db, IntegrationsAdmin admin, IClock clock)
    : ICommandHandler<SyncGlobalGitHubConnectionCommand, int>
{
    public async ValueTask<int> Handle(SyncGlobalGitHubConnectionCommand c, CancellationToken ct)
    {
        await admin.RequireAsync(ct);
        if (await db.GlobalGetAsync(c.Id, ct) is null) throw SaveGlobalGitHubConnectionCommandHandler.NotFound();
        return await db.GlobalSyncNowAsync(c.Id, clock.UtcNow, ct);
    }
}
