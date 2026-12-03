using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Handover;

[Access(AccessKind.Authenticated)]
public sealed record HandoverUserWorkCommand(Guid FromUserId, Guid ToUserId, IReadOnlyList<Guid> ProjectIds, bool MoveItems, bool MoveOwner)
    : ICommand<HandoverResult>;

public sealed class HandoverUserWorkCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, ProjectMembers members,
    HandoverWork work) : ICommandHandler<HandoverUserWorkCommand, HandoverResult>
{
    public async ValueTask<HandoverResult> Handle(HandoverUserWorkCommand c, CancellationToken ct)
    {
        var me = user.RequireUser();
        if (c.FromUserId == c.ToUserId)
            throw new ValidationException(new Dictionary<string, string> { ["to_user_id"] = "Pick someone other than the person handing over" });
        var receiver = await db.ProjectInviteUserAsync(c.ToUserId, ct);
        var result = new HandoverResult([], [], 0);
        var moved = 0;
        foreach (var project in await ProjectsAsync(c.ProjectIds, me, ct))
        {
            var toRole = await db.ProjectGetMemberRoleAsync(project.Id, c.ToUserId, ct);
            if (toRole is null || receiver?.Status != UserStatuses.Active)
            {
                result.Skipped.Add(project.Id);
                continue;
            }
            if (c.MoveOwner && await db.ProjectGetMemberRoleAsync(project.Id, c.FromUserId, ct) == ProjectRoles.Owner)
            {
                await members.SetAsync(project, c.FromUserId, ProjectRole.Admin, me, ct);
                await members.SetAsync(project, c.ToUserId, ProjectRole.Owner, me, ct);
                toRole = ProjectRoles.Owner;
            }
            if (c.MoveItems) moved += await work.MoveItemsAsync(project, c.FromUserId, c.ToUserId, ct);
            await ProjectAudit.WriteAsync(db, clock, project.Id, me, c.ToUserId, null, HandoverWork.Handover, toRole, ct);
            result.Done.Add(project.Id);
        }
        return result with { ItemsMoved = moved };
    }

    private async Task<List<ProjectDetailRow>> ProjectsAsync(IReadOnlyList<Guid> ids, Guid me, CancellationToken ct)
    {
        var picked = ids.Count > 0
            ? [.. ids.Distinct()]
            : (await db.HandoverAdminProjectsAsync(me, user.IsInstanceAdmin, ct))
                .Where(p => user.KeyWorkspaceId is not { } key || key == p.WorkspaceId).Select(p => p.Id).ToList();
        var projects = new List<ProjectDetailRow>(picked.Count);
        foreach (var id in picked)
            projects.Add(user.IsInstanceAdmin && user.KeyWorkspaceId is null
                ? await db.ProjectGetAsync(id, me, ct) ?? throw ProjectAccess.NotFound()
                : await access.RequireAsync(id, ProjectRole.Admin, ct));
        return projects;
    }
}
