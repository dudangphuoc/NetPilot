using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Mail;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

public static class ProjectInvites
{
    public const string Pending = "pending";
    public const string Expired = "expired";
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public static string NewToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim())));

    public static string Link(string token) => $"/projects/invite/{token}";

    public static async Task<InviteCreated> CreateAsync(IWriteSession db, IClock clock, MailOptions mail, ProjectDetailRow project, Guid inviter,
        ProjectRole inviterRole, string name, string email, string role, CancellationToken ct)
    {
        InviteProjectMemberCommandHandler.RequireInvitee(name, email);
        var granted = ProjectRoles.Grantable(string.IsNullOrWhiteSpace(role) ? ProjectRoles.Write : role);
        if (granted > inviterRole)
            throw new ForbiddenException("TASKS_INVITE_ROLE", $"You cannot invite as {ProjectRoles.Name(granted)}; your role is {ProjectRoles.Name(inviterRole)}");
        var (to, toName, roleName) = (email.Trim(), name.Trim(), ProjectRoles.Name(granted));
        if (await db.ProjectFindUserByEmailAsync(to, ct) is { } existing && await db.ProjectGetMemberRoleAsync(project.Id, existing, ct) is not null)
            throw new ConflictException("TASKS_ALREADY_MEMBER", "This email already belongs to a member of the project");
        var (now, token, id) = (clock.UtcNow, NewToken(), Ids.New());
        var expires = now + Lifetime;
        await db.ProjectInviteRevokeOpenAsync(project.Id, to, now, ct);
        await db.ProjectInviteInsertAsync(id, project.Id, toName, to, roleName, Hash(token), inviter, now, expires, ct);
        await ProjectAudit.WriteAsync(db, clock, project.Id, inviter, null, to, ProjectAudit.InviteCreated, roleName, ct);
        if (mail.Enabled)
        {
            var from = await db.ProjectInviteUserAsync(inviter, ct);
            var message = MailTemplates.ProjectInvite(mail, to, toName, from?.Name ?? "Copilot", project.Name, roleName, expires, token);
            await MailOutbox.EnqueueAsync(db, clock, MailTemplates.ProjectInviteKind, message, ct);
        }
        return new InviteCreated(id, Link(token), mail.Enabled);
    }

    public static async Task<InviteAccepted> AcceptAsync(IWriteSession db, IClock clock, ProjectMembers members, string token, Guid userId, CancellationToken ct)
    {
        var account = await AccessUsers.RequireActiveAsync(db, userId, ct);
        var invite = await RequireOpenAsync(db, clock, token, ct);
        if (!string.Equals(invite.Email.Trim(), account.Email.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new ForbiddenException("TASKS_INVITE_EMAIL_MISMATCH", "This invite was sent to another email address");
        var project = await db.ProjectGetAsync(invite.ProjectId, userId, ct) ?? throw ProjectAccess.NotFound();
        var role = ProjectRoles.Parse(invite.Role) ?? ProjectRole.Read;
        var current = ProjectRoles.Parse(project.Role);
        if (current is null || current < role) await members.SetAsync(project, userId, role, invite.CreatedBy, ct);
        await db.ProjectInviteAcceptAsync(invite.Id, userId, clock.UtcNow, ct);
        await ProjectAudit.WriteAsync(db, clock, project.Id, userId, userId, account.Email, ProjectAudit.InviteAccepted, invite.Role, ct);
        return new InviteAccepted(project.Id, project.WorkspaceId, ProjectRoles.Name(current is { } c && c > role ? c : role));
    }

    public static async Task<ProjectInviteRow> RequireOpenAsync(IReadSession db, IClock clock, string token, CancellationToken ct)
    {
        var invite = token.Trim().Length is >= 16 and <= 128 ? await db.ProjectInviteByTokenAsync(Hash(token), clock.UtcNow, ct) : null;
        if (invite?.State == Expired) throw new ForbiddenException("TASKS_INVITE_EXPIRED", "This invite has expired; ask for a new one");
        if (invite?.State != Pending) throw new NotFoundException("TASKS_INVITE_NOT_FOUND", "No open invite for this link");
        return invite;
    }
}
