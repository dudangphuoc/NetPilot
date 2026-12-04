using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record RequestProjectJoinCommand(string JoinCode, string Role, string Message) : ICommand<Guid>;

public sealed class RequestProjectJoinCommandHandler(IWriteSession db, ICurrentUser user, IClock clock) : ICommandHandler<RequestProjectJoinCommand, Guid>
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);

    public async ValueTask<Guid> Handle(RequestProjectJoinCommand c, CancellationToken ct)
    {
        var me = user.RequireUser();
        var account = await AccessUsers.RequireActiveAsync(db, me, ct);
        var project = await GetJoinTargetQueryHandler.FindAsync(db, c.JoinCode, me, ct);
        var role = ProjectRoles.Parse(string.IsNullOrWhiteSpace(c.Role) ? ProjectRoles.Write : c.Role.Trim().ToLowerInvariant());
        var message = (c.Message ?? "").Trim();
        IdentityRules.Require(("role", role is ProjectRole.Read or ProjectRole.Write, "write or read"), ("message", message.Length <= 500, "At most 500 characters"));
        var granted = role ?? ProjectRole.Read;
        if (project.Role is not null) throw new ConflictException("TASKS_ALREADY_MEMBER", "You are already a member of this project");
        var now = clock.UtcNow;
        await db.ProjectJoinRequestExpireOpenAsync(project.Id, me, now, ct);
        if (await db.ProjectJoinRequestOpenExistsAsync(project.Id, me, ct))
            throw new ConflictException("TASKS_JOIN_PENDING", "Your request to join this project is still waiting for a decision");
        var id = Ids.New();
        await db.ProjectJoinRequestInsertAsync(id, project.Id, me, ProjectRoles.Name(granted), message, now, now + Lifetime, ct);
        await ProjectAudit.WriteAsync(db, clock, project.Id, me, me, account.Email, ProjectAudit.RequestCreated, ProjectRoles.Name(granted), ct);
        return id;
    }
}
