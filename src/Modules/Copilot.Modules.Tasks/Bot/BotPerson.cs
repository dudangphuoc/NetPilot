using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Bot;

public sealed class BotPerson(IWriteSession db, IClock clock, ProjectMembers members)
{
    public const string Name = "BOT";

    public async Task<Guid> EnsureAsync(Guid workspaceId, Guid projectId, CancellationToken ct)
    {
        var project = await db.BotProjectGetAsync(workspaceId, projectId, ct) ?? throw ProjectAccess.NotFound();
        var user = project.BotUserId ?? await CreateUserAsync(workspaceId, projectId, ct);
        if (await db.FindPersonByUserAsync(workspaceId, user, ct) is null)
            await db.UpsertPersonAsync(Ids.New(), workspaceId, user, Name, null, null, null, clock.UtcNow, ct);
        return user;
    }

    public async Task<Guid> EnsureMemberAsync(Guid workspaceId, Guid projectId, CancellationToken ct)
    {
        var user = await EnsureAsync(workspaceId, projectId, ct);
        if (await db.ProjectGetMemberRoleAsync(projectId, user, ct) == ProjectRoles.Write) return user;
        await db.ProjectUpsertMemberAsync(projectId, user, ProjectRoles.Write, null, clock.UtcNow, ct);
        await members.SyncAsync(workspaceId, user, ProjectRole.Write, ct);
        return user;
    }

    private async Task<Guid> CreateUserAsync(Guid workspaceId, Guid projectId, CancellationToken ct)
    {
        var user = Ids.New();
        await db.BotInsertUserAsync(user, $"bot-{projectId:N}@project.invalid", Name, clock.UtcNow, ct);
        await db.BotSetUserAsync(workspaceId, projectId, user, ct);
        return user;
    }
}
