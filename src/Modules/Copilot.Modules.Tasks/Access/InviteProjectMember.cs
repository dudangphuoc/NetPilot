using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Mail;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record InviteProjectMemberCommand(Guid ProjectId, string Name, string Email, string Role) : ICommand<InviteCreated>;

public sealed class InviteProjectMemberCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, MailOptions mail, ProjectAccess access)
    : ICommandHandler<InviteProjectMemberCommand, InviteCreated>
{
    public async ValueTask<InviteCreated> Handle(InviteProjectMemberCommand c, CancellationToken ct)
    {
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var inviter = user.RequireUser();
        return await ProjectInvites.CreateAsync(db, clock, mail, project, inviter, ProjectRoles.Parse(project.Role) ?? ProjectRole.Admin, c.Name, c.Email, c.Role, ct);
    }

    public static void RequireInvitee(string? name, string? email) => IdentityRules.Require(
        ("name", IdentityRules.IsName(name ?? ""), "1–80 characters"),
        ("email", IdentityRules.IsEmail((email ?? "").Trim()), "A valid email address"));
}
