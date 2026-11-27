using System.Security.Cryptography;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Modules.Identity.Workspaces;
using Copilot.Security;

namespace Copilot.Modules.Identity.Invites;

/// <summary>An invite code to the workspace with a role (member.manage; an owner invite needs an owner). Sign-up with
/// the code joins this workspace instead of creating a personal one; a signed-in user joins with it too.</summary>
[RequiresPermission("member.manage")]
public sealed record CreateInviteCommand(Guid WorkspaceId, string Role, int Days = 7, int? MaxUses = null) : ICommand<string>;

/// <summary>Handles <see cref="CreateInviteCommand"/>.</summary>
public sealed class CreateInviteCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, RoleMatrix roles) : ICommandHandler<CreateInviteCommand, string>
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public async ValueTask<string> Handle(CreateInviteCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("role", await roles.ExistsAsync(c.Role, ct), "Unknown role"), ("days", c.Days is >= 0 and <= 365, "0–365 (0 = never expires)"),
            ("max_uses", c.MaxUses is null or > 0, "Positive or empty"));
        await MemberRules.RequireOwnerChangeAsync(db, user, c.WorkspaceId, null, c.Role, ct);
        var code = string.Concat(RandomNumberGenerator.GetItems<char>(Alphabet, 10));
        var now = clock.UtcNow;
        await db.InsertInviteAsync(code, c.WorkspaceId, c.Role, user.RequireUser(), now, c.Days == 0 ? null : now.AddDays(c.Days), c.MaxUses, ct);
        return code;
    }
}
