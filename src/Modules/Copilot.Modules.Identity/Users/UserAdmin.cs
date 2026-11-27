using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Users;

/// <summary>Checks shared by the user admin commands: the user exists, and an admin never locks themself out.</summary>
public static class UserAdmin
{
    public static async Task<UserAdminRow> RequireAsync(IReadSession db, Guid id, CancellationToken ct) =>
        await db.GetUserAdminAsync(id, ct) ?? throw new NotFoundException("IAM_USER_NOT_FOUND", "No such user");

    public static void NotSelf(ICurrentUser user, Guid id, string what)
    {
        if (user.UserId == id) throw new ForbiddenException("IAM_SELF_CHANGE", $"You cannot {what} your own account");
    }
}
