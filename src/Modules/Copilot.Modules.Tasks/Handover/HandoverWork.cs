using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Users;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Handover;

public sealed class HandoverWork(IWriteSession db, IClock clock, ProjectMembers members, ItemWriter items)
{
    public const string Offboarded = "offboarded";
    public const string Handover = "handover";

    public async Task OffboardAsync(Guid userId, OffboardPlan plan, Guid? actor, CancellationToken ct)
    {
        foreach (var p in await db.HandoverMemberProjectsAsync(userId, ct))
        {
            var project = await db.ProjectGetAsync(p.Id, null, ct) ?? throw ProjectAccess.NotFound();
            await members.RemoveAsync(project, userId, ct);
            await ProjectAudit.WriteAsync(db, clock, p.Id, actor, userId, null, Offboarded, p.Role, ct);
            var to = plan.PerProject.TryGetValue(p.Id, out var picked) ? picked : plan.DefaultTo;
            if (to == Guid.Empty) continue;
            var toRole = await db.ProjectGetMemberRoleAsync(p.Id, to, ct);
            if (p.Role == ProjectRoles.Owner)
            {
                await members.SetAsync(project, to, ProjectRole.Owner, actor, ct);
                toRole = ProjectRoles.Owner;
            }
            if (toRole is null) continue;
            var moved = await MoveItemsAsync(project, userId, to, ct);
            if (moved > 0 || p.Role == ProjectRoles.Owner) await ProjectAudit.WriteAsync(db, clock, p.Id, actor, to, null, Handover, toRole, ct);
        }
        await db.HandoverCloseOpenAccessAsync(userId, clock.UtcNow, ct);
    }

    public async Task<int> MoveItemsAsync(ProjectDetailRow project, Guid from, Guid to, CancellationToken ct)
    {
        var open = await db.HandoverOpenItemsAsync(project.WorkspaceId, project.Id, from, ct);
        if (open.Count == 0) return 0;
        var person = await PersonAsync(project.WorkspaceId, to, ct);
        var fields = new TaskItemFields { AssigneePersonId = new TaskField<Guid?>(person) };
        foreach (var item in open) await items.ApplyAsync(new TaskItemPatch(project.WorkspaceId, item.Id, fields), TaskSources.Copilot, ct);
        return open.Count;
    }

    private async Task<Guid> PersonAsync(Guid workspaceId, Guid userId, CancellationToken ct)
    {
        if (await db.FindPersonByUserAsync(workspaceId, userId, ct) is { } existing) return existing;
        var account = await db.ProjectInviteUserAsync(userId, ct) ?? throw new NotFoundException("TASKS_MEMBER_NOT_FOUND", "No such account");
        var id = Ids.New();
        await db.UpsertPersonAsync(id, workspaceId, userId, account.Name, account.Email, null, null, clock.UtcNow, ct);
        return id;
    }
}
