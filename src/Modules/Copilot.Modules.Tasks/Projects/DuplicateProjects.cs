using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity;
using Copilot.Modules.Identity.Mail;
using Copilot.Modules.Providers.Connections;
using Copilot.Modules.Providers.Persistence;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Ai;
using Copilot.Modules.Tasks.Bot;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Views;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Projects;

public sealed partial class DuplicateProjects(IWriteSession db, IClock clock, ProjectMembers members, BotPerson bot, MailOptions mail, ProjectAccess access,
    IMediator mediator, IEnumerable<IProjectDuplicateStep> steps)
{
    public async Task<ProjectDetailRow> InsertAsync(string key, string name, string summary, string template, Guid owner, CancellationToken ct)
    {
        var (workspaceId, projectId, now) = (Ids.New(), Ids.New(), clock.UtcNow);
        await db.ProjectInsertWorkspaceAsync(workspaceId, $"p-{workspaceId:N}", name, now, ct);
        await db.ProjectInsertAsync(projectId, workspaceId, key, name, summary, template, owner, now, ct);
        await db.ProjectUpsertMemberAsync(projectId, owner, ProjectRoles.Owner, owner, now, ct);
        await members.SyncAsync(workspaceId, owner, ProjectRole.Owner, ct);
        await bot.EnsureAsync(workspaceId, projectId, ct);
        return await db.ProjectGetAsync(projectId, owner, ct) ?? throw ProjectAccess.NotFound();
    }

    public async Task CopyStructureAsync(ProjectDetailRow source, ProjectDetailRow target, Guid actor, CancellationToken ct)
    {
        var (sw, sp, tw, tp, now) = (source.WorkspaceId, source.Id, target.WorkspaceId, target.Id, clock.UtcNow);
        await db.DuplicateSetSourceAsync(tw, tp, sp, ct);
        await db.DuplicateFieldsAsync(sw, sp, tw, tp, now, ct);
        await db.DuplicateFieldOptionsAsync(sw, sp, tw, tp, ct);
        await CopyViewsAsync(source, target, actor, ct);
        await db.DuplicateWorkflowsAsync(sw, sp, tw, tp, now, ct);
        await db.DuplicateTransitionsAsync(sw, sp, tw, tp, ct);
        await db.DuplicateSprintsAsync(sw, sp, tw, tp, now, ct);
        await db.DuplicateBotJobsAsync(sw, sp, tw, tp, actor, now, ct);
        foreach (var step in steps.Where(s => !s.CopiesConnection)) await step.CopyAsync(sp, tp, db, ct);
    }

    public async Task CopyOpenItemsAsync(ProjectDetailRow source, ProjectDetailRow target, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var count = await db.DuplicateOpenItemsAsync(source.WorkspaceId, source.Id, target.WorkspaceId, target.Id, target.Key, now, ct);
        await db.DuplicateFieldValuesAsync(source.WorkspaceId, source.Id, target.WorkspaceId, target.Id, now, ct);
        if (count > 0) await db.DuplicateKeyCounterAsync(target.WorkspaceId, target.Key, count, ct);
    }

    public async Task<int> InviteMembersAsync(ProjectDetailRow source, ProjectDetailRow target, Guid inviter, CancellationToken ct)
    {
        var invited = 0;
        foreach (var m in await access.ListMembersAsync(source.Id, ct))
        {
            var email = m.Email.Trim();
            if (m.UserId == inviter || !IdentityRules.IsEmail(email) || email.EndsWith(BotDomain, StringComparison.OrdinalIgnoreCase)) continue;
            var role = m.Role == ProjectRoles.Owner ? ProjectRoles.Admin : m.Role;
            await ProjectInvites.CreateAsync(db, clock, mail, target, inviter, ProjectRole.Owner, InviteeName(m.Name, email), email, role, ct);
            invited++;
        }
        return invited;
    }

    public async Task CopyConnectionsAsync(ProjectDetailRow source, ProjectDetailRow target, CancellationToken ct)
    {
        if (await db.ProjectAiGetAsync(source.WorkspaceId, source.Id, ct) is { BotConnectionId: { } connection } ai)
        {
            var shared = (await mediator.Query(new ListConnectionsQuery(source.WorkspaceId), ct))
                .Any(c => c.Id == connection && c.OwnerKind == OwnerKind.Instance && c.Protocol == ProviderProtocol.Chat);
            if (shared) await db.ProjectAiSetAsync(target.WorkspaceId, target.Id, connection, ai.BotModel, clock.UtcNow, ct);
        }
        foreach (var step in steps.Where(s => s.CopiesConnection)) await step.CopyAsync(source.Id, target.Id, db, ct);
    }

    private const string BotDomain = "@project.invalid";

    private async Task CopyViewsAsync(ProjectDetailRow source, ProjectDetailRow target, Guid actor, CancellationToken ct)
    {
        var map = (await db.DuplicateFieldMapAsync(source.WorkspaceId, source.Id, target.Id, ct)).ToDictionary(r => r.SourceId, r => r.TargetId);
        foreach (var view in await db.ViewListAsync(source.WorkspaceId, source.Id, ct))
        {
            var config = GuidText().Replace(view.Config, m => Guid.TryParse(m.Value, out var id) && map.TryGetValue(id, out var to) ? to.ToString() : m.Value);
            await db.ViewInsertAsync(Ids.New(), target.WorkspaceId, target.Id, view.Name, view.Layout, config, actor, clock.UtcNow, ct);
        }
    }

    private static string InviteeName(string name, string email)
    {
        if (IdentityRules.IsName(name)) return name.Trim();
        var local = email[..email.IndexOf('@')];
        return local.Length > 80 ? local[..80] : local;
    }

    [GeneratedRegex("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")]
    private static partial Regex GuidText();
}
