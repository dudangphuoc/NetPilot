using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Users;

[Access(AccessKind.InstanceAdmin)]
public sealed record OffboardUserCommand(Guid UserId, Guid? DefaultTo, IReadOnlyDictionary<Guid, Guid> PerProject) : ICommand<bool>;

public sealed class OffboardUserCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, IEnumerable<IUserOffboardStep> steps)
    : ICommandHandler<OffboardUserCommand, bool>
{
    public async ValueTask<bool> Handle(OffboardUserCommand c, CancellationToken ct)
    {
        UserAdmin.NotSelf(user, c.UserId, "offboard");
        var target = await UserAdmin.RequireAsync(db, c.UserId, ct);
        if (target.Status == UserStatuses.Offboarded) throw new ConflictException("IAM_USER_OFFBOARDED", "This account is already offboarded");
        await RequireRecipientsAsync(c, ct);
        var owned = await db.OffboardOwnedProjectsAsync(c.UserId, ct);
        var missing = owned.Where(p => c.DefaultTo is null && !c.PerProject.ContainsKey(p.ProjectId)).Select(p => p.Key).ToList();
        if (missing.Count > 0)
            throw new ConflictException("IAM_OFFBOARD_OWNER_REQUIRED", $"Pick a new owner for every project this person owns: {string.Join(", ", missing)}");
        var now = clock.UtcNow;
        await db.UserStatusSetAsync(c.UserId, UserStatuses.Offboarded, now, user.UserId, ct);
        await db.SetUserDisabledAsync(c.UserId, now, ct);
        await db.RevokeUserAccessAsync(c.UserId, now, ct);
        var plan = new OffboardPlan(c.DefaultTo ?? Guid.Empty, c.PerProject);
        foreach (var step in steps) await step.RunAsync(c.UserId, plan, db, ct);
        return true;
    }

    private async Task RequireRecipientsAsync(OffboardUserCommand c, CancellationToken ct)
    {
        var errors = new Dictionary<string, string>();
        if (c.DefaultTo is { } d && (d == c.UserId || !await db.OffboardRecipientAsync(d, ct)))
            errors["default_to_user_id"] = "Must be another active account";
        foreach (var (project, to) in c.PerProject)
            if (to == c.UserId || !await db.OffboardRecipientAsync(to, ct))
                errors[$"per_project.{project}"] = "Must be another active account";
        if (errors.Count > 0) throw new ValidationException(errors);
    }
}
