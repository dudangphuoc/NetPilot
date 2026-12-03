using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Mail;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Portfolio;

[Access(AccessKind.Authenticated)]
public sealed record BulkInviteCommand(IReadOnlyList<PortfolioInvitee> Invitees, IReadOnlyList<Guid> ProjectIds, string Role) : ICommand<PortfolioBulkResult>;

public sealed class BulkInviteCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, MailOptions mail, ProjectAccess access)
    : ICommandHandler<BulkInviteCommand, PortfolioBulkResult>
{
    public const int MaxInvitees = 200;

    public async ValueTask<PortfolioBulkResult> Handle(BulkInviteCommand c, CancellationToken ct)
    {
        Validate(c.Invitees);
        var role = ProjectRoles.Name(ProjectRoles.Grantable(string.IsNullOrWhiteSpace(c.Role) ? ProjectRoles.Write : c.Role));
        var inviter = user.RequireUser();
        var projects = await PortfolioTargets.RequireAdminAsync(db, user, access, c.ProjectIds, ct);
        var people = new List<(PortfolioInvitee Invitee, Guid? UserId)>(c.Invitees.Count);
        foreach (var invitee in c.Invitees) people.Add((invitee, await db.ProjectFindUserByEmailAsync(invitee.Email.Trim(), ct)));
        var roles = await PortfolioTargets.RolesAsync(db, user, projects, [.. people.Where(p => p.UserId is not null).Select(p => p.UserId!.Value).Distinct()], ct);
        var result = new PortfolioBulkResult([], []);
        foreach (var project in projects)
        {
            var inviterRole = ProjectRoles.Parse(project.Role) ?? ProjectRole.Admin;
            foreach (var (invitee, userId) in people)
            {
                var email = invitee.Email.Trim();
                if (userId is { } id && roles.ContainsKey((project.Id, id)))
                {
                    result.Skipped.Add(new(project.Id, id, email, PortfolioBulkResult.AlreadyMember));
                    continue;
                }
                await ProjectInvites.CreateAsync(db, clock, mail, project, inviter, inviterRole, invitee.Name, email, role, ct);
                result.Applied.Add(new(project.Id, userId, email, ""));
            }
        }
        return result;
    }

    private static void Validate(IReadOnlyList<PortfolioInvitee> invitees)
    {
        var errors = new Dictionary<string, string>();
        if (invitees.Count is 0 or > MaxInvitees) errors["invitees"] = $"1–{MaxInvitees} people";
        for (var i = 0; i < invitees.Count; i++)
        {
            if (!IdentityRules.IsName(invitees[i].Name ?? "")) errors[$"invitees[{i}].name"] = "1–80 characters";
            if (!IdentityRules.IsEmail((invitees[i].Email ?? "").Trim())) errors[$"invitees[{i}].email"] = "A valid email address";
        }
        if (errors.Count > 0) throw new ValidationException(errors);
    }
}
