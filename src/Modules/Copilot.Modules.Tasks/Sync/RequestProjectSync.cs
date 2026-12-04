using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Sync;

[Access(AccessKind.Authenticated)]
public sealed record RequestProjectSyncCommand(Guid ProjectId, string Source) : ICommand<bool>;

public sealed class RequestProjectSyncCommandHandler(IWriteSession db, IClock clock, ProjectAccess access, IEnumerable<IProjectSyncSource> sources)
    : ICommandHandler<RequestProjectSyncCommand, bool>
{
    public async ValueTask<bool> Handle(RequestProjectSyncCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var source = sources.FirstOrDefault(s => s.Source == c.Source.Trim().ToLowerInvariant())
            ?? throw new InvalidArgumentException("TASKS_SYNC_SOURCE", "source must be jira or github", new Dictionary<string, string> { ["source"] = "jira | github" });
        return await source.RequestAsync(db, project.WorkspaceId, clock.UtcNow, ct)
            ?? throw new NotFoundException("TASKS_SYNC_NOT_CONNECTED", $"This project has no {source.Source} connection");
    }
}
