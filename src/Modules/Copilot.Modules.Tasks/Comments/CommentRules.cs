using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Comments;

public static class CommentRules
{
    public const string JiraPrefix = TaskSources.Jira + ":";

    public static async Task<Guid?> PersonAsync(IReadSession db, ICurrentUser user, Guid workspaceId, CancellationToken ct) =>
        user.UserId is { } u ? await db.FindPersonByUserAsync(workspaceId, u, ct) : null;

    public static bool IsAuthor(Guid? authorUser, Guid? authorPerson, Guid? user, Guid? person) =>
        user is not null && (authorUser == user || (authorUser is null && person is not null && authorPerson == person));

    public static bool PushedToJira(string? externalId) => externalId?.StartsWith(JiraPrefix, StringComparison.Ordinal) == true;
}
