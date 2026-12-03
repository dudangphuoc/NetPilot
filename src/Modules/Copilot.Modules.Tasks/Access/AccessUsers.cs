using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity;

namespace Copilot.Modules.Tasks.Access;

public static class AccessUsers
{
    public static async Task<AccessUserRow> RequireActiveAsync(IReadSession db, Guid userId, CancellationToken ct)
    {
        var account = await db.ProjectInviteUserAsync(userId, ct) ?? throw new NotFoundException("TASKS_USER_NOT_FOUND", "No such account");
        if (account.Status != UserStatuses.Active)
            throw new ForbiddenException("TASKS_ACCOUNT_NOT_ACTIVE", $"An account that is {account.Status} cannot join projects");
        return account;
    }

    public static async Task<Dictionary<Guid, ProjectUserNames>> NamesAsync(IReadSession db, IEnumerable<Guid?> ids, CancellationToken ct)
    {
        Guid[] wanted = [.. ids.OfType<Guid>().Distinct()];
        if (wanted.Length == 0) return new();
        return (await Persistence.ProjectsSql.ProjectListUsersAsync(db, wanted, ct)).ToDictionary(u => u.Id, u => new ProjectUserNames(u.Name, u.Email));
    }
}
