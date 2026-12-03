using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tools.Persistence;

namespace Copilot.Modules.Tools.Global;

public sealed class GlobalMcpAccess(IReadSession db, ICurrentUser user)
{
    public async Task<Guid> WorkspaceAsync(CancellationToken ct) =>
        await db.IntegrationsWorkspaceAsync(ct) ?? throw new PreconditionException("TOOL_MCP_GLOBAL_MISSING", "The integrations workspace is missing: run the migrations");

    public async Task RequireAdminAsync(CancellationToken ct)
    {
        if (user.IsSystem || user.KeyWorkspaceId is null && (user.IsInstanceAdmin || user.UserId is { } id && await db.ToolsIntegrationsAdminAsync(id, ct))) return;
        throw new ForbiddenException("TASKS_INTEGRATIONS_ADMIN", "Only instance administrators and integrations administrators manage global MCP servers");
    }

    public async Task RequireProjectAdminAsync(Guid workspaceId, CancellationToken ct)
    {
        if (user.IsSystem) return;
        if (user.KeyWorkspaceId is { } key && key != workspaceId) throw NotFound();
        var role = await db.WorkspaceAdminCheckAsync(workspaceId, user.RequireUser(), ct) ?? throw NotFound();
        if (role is not ("owner" or "admin"))
            throw new ForbiddenException("TASKS_PROJECT_ROLE", $"Linking MCP servers needs the admin role in the project; you have {role}");
    }

    private static NotFoundException NotFound() => new("TASKS_PROJECT_NOT_FOUND", "No such project");
}
