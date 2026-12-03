using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.People;

[RequiresPermission("tasks.admin")]
public sealed record LinkTaskPersonCommand(Guid WorkspaceId, Guid? PersonId, string DisplayName, string? Email, Guid? UserId, string? JiraAccountId,
    string? GithubLogin) : ICommand<Guid>;

public sealed class LinkTaskPersonCommandHandler(IWriteSession db, IClock clock, TaskPolicies policies) : ICommandHandler<LinkTaskPersonCommand, Guid>
{
    public async ValueTask<Guid> Handle(LinkTaskPersonCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Core, ct);
        var (name, email, jira, github) = (c.DisplayName.Trim(), Blank(c.Email), Blank(c.JiraAccountId), Blank(c.GithubLogin));
        if (name.Length is 0 or > 200 || email?.Length > 254 || jira?.Length > 128 || github?.Length > 64)
            throw new ValidationException(new Dictionary<string, string>
                { ["person"] = "display name 1–200, email ≤ 254, Jira account ≤ 128, GitHub login ≤ 64 characters" });
        if (c.PersonId is { } existing && !await db.PersonExistsAsync(c.WorkspaceId, existing, ct))
            throw new NotFoundException("TASKS_PERSON_NOT_FOUND", "No such person");
        var id = c.PersonId ?? Ids.New();
        if (c.UserId is { } userId && !await db.IsWorkspaceMemberAsync(c.WorkspaceId, userId, ct) && !await db.PersonUserAllowedAsync(c.WorkspaceId, id, userId, ct))
            throw new ValidationException(new Dictionary<string, string> { ["user_id"] = "The user is not a member of this workspace" });
        if (await db.PersonLinkTakenAsync(c.WorkspaceId, id, c.UserId, jira, github, ct))
            throw new ConflictException("TASKS_PERSON_LINK_TAKEN", "Another person already holds this user, Jira account or GitHub login");
        await db.UpsertPersonAsync(id, c.WorkspaceId, c.UserId, name, email, jira, github, clock.UtcNow, ct);
        return id;
    }

    private static string? Blank(string? s) => s?.Trim() is { Length: > 0 } t ? t : null;
}
