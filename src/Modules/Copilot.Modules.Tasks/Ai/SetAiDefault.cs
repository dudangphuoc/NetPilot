using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Ai;

[Access(AccessKind.Authenticated)]
public sealed record SetAiDefaultCommand(Guid? ConnectionId, string? Model) : ICommand<AiDefaultRow>;

public sealed class SetAiDefaultCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, IntegrationsAdmin admin, ProjectAiChoices choices)
    : ICommandHandler<SetAiDefaultCommand, AiDefaultRow>
{
    public async ValueTask<AiDefaultRow> Handle(SetAiDefaultCommand c, CancellationToken ct)
    {
        await admin.RequireAsync(ct);
        var model = c.ConnectionId is { } id ? await choices.RequireModelAsync(null, id, c.Model, ct) : null;
        await db.AiDefaultSetAsync(c.ConnectionId, model, user.UserId, clock.UtcNow, ct);
        return new AiDefaultRow(c.ConnectionId, model);
    }
}
