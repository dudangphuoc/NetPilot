using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Tasks.Extensibility;

public sealed class IntegrationsAdmin(IReadSession db, ICurrentUser user)
{
    public async Task<bool> IsAsync(CancellationToken ct) =>
        user.IsSystem || user.IsInstanceAdmin && user.KeyWorkspaceId is null
        || user.UserId is { } id && user.KeyWorkspaceId is null && await db.UserIsIntegrationsAdminAsync(id, ct);

    public async Task RequireAsync(CancellationToken ct)
    {
        if (!await IsAsync(ct))
            throw new ForbiddenException("TASKS_INTEGRATIONS_ADMIN", "Only instance administrators and integrations administrators manage global connections");
    }
}
