using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Ai;

[Access(AccessKind.Authenticated)]
public sealed record SetProjectAiCommand(Guid ProjectId, Guid? ConnectionId, string? Model) : ICommand<ProjectAiRow>;

public sealed class SetProjectAiCommandHandler(IWriteSession db, IClock clock, ProjectAccess access, ProjectAiChoices choices)
    : ICommandHandler<SetProjectAiCommand, ProjectAiRow>
{
    public async ValueTask<ProjectAiRow> Handle(SetProjectAiCommand c, CancellationToken ct)
    {
        var p = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var model = c.ConnectionId is { } id ? await choices.RequireModelAsync(p.WorkspaceId, id, c.Model, ct) : null;
        await db.ProjectAiSetAsync(p.WorkspaceId, p.Id, c.ConnectionId, model, clock.UtcNow, ct);
        return await db.ProjectAiGetAsync(p.WorkspaceId, p.Id, ct) ?? throw ProjectAccess.NotFound();
    }
}
