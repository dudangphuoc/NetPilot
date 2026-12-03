using Copilot.Data;

namespace Copilot.Modules.Tasks.Persistence;

public static partial class TasksSql
{
    [SqlQuery("Tasks/GetItem.sql")]
    public static partial Task<ItemRow?> GetItemAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/LockItem.sql")]
    public static partial Task<ItemRow?> LockItemAsync(this IWriteSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/ListItems.sql")]
    public static partial Task<List<ItemRow>> ListItemsAsync(this IReadSession db, Guid workspaceId, Guid? projectId, string? status, Guid? assigneePersonId,
        Guid? afterId, int limit, CancellationToken ct);

    [SqlQuery("Tasks/InsertItem.sql")]
    public static partial Task InsertItemAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid? projectId, string key, string title, string description,
        string status, string statusCategory, Guid? assigneePersonId, Guid? reporterPersonId, string? priority, DateTimeOffset? dueAt, int? estimateSeconds,
        decimal? storyPoints, string[] labels, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/UpdateItem.sql")]
    public static partial Task<int> UpdateItemAsync(this IWriteSession db, Guid workspaceId, Guid id, int version, string key, Guid? projectId, string title,
        string description, string status, string statusCategory, Guid? assigneePersonId, string? priority, DateTimeOffset? dueAt, int? estimateSeconds,
        decimal? storyPoints, string[] labels, DateTimeOffset? deletedRemoteAt, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/InsertItemEvents.sql")]
    public static partial Task InsertItemEventsAsync(this IWriteSession db, Guid workspaceId, Guid itemId, Guid[] ids, string[] fields, string?[] olds,
        string?[] news, string source, Guid? actorPersonId, DateTimeOffset at, CancellationToken ct);

    [SqlQuery("Tasks/ListItemEvents.sql")]
    public static partial Task<List<ItemEventRow>> ListItemEventsAsync(this IReadSession db, Guid workspaceId, Guid itemId, int limit, CancellationToken ct);

    [SqlQuery("Tasks/NextItemNumber.sql")]
    public static partial Task<int> NextItemNumberAsync(this IWriteSession db, Guid workspaceId, string prefix, CancellationToken ct);

    [SqlQuery("Tasks/ItemRefsExist.sql")]
    public static partial Task<bool> ItemRefsExistAsync(this IReadSession db, Guid workspaceId, Guid? projectId, Guid? assigneePersonId, CancellationToken ct);

    [SqlQuery("Tasks/GetProjectKey.sql")]
    public static partial Task<string?> GetProjectKeyAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/ListProjects.sql")]
    public static partial Task<List<ProjectRow>> ListProjectsAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Tasks/ListPeople.sql")]
    public static partial Task<List<PersonRow>> ListPeopleAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Tasks/FindPersonByUser.sql")]
    public static partial Task<Guid?> FindPersonByUserAsync(this IReadSession db, Guid workspaceId, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks/PersonExists.sql")]
    public static partial Task<bool> PersonExistsAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/PersonLinkTaken.sql")]
    public static partial Task<bool> PersonLinkTakenAsync(this IReadSession db, Guid workspaceId, Guid id, Guid? userId, string? jiraAccountId,
        string? githubLogin, CancellationToken ct);

    [SqlQuery("Tasks/UpsertPerson.sql")]
    public static partial Task UpsertPersonAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid? userId, string displayName, string? email,
        string? jiraAccountId, string? githubLogin, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ListPolicies.sql")]
    public static partial Task<List<FeaturePolicyRow>> ListPoliciesAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Tasks/UpsertPolicy.sql")]
    public static partial Task UpsertPolicyAsync(this IWriteSession db, Guid workspaceId, string feature, bool enabled, string settings, Guid? updatedBy,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/ItemKeyTaken.sql")]
    public static partial Task<bool> ItemKeyTakenAsync(this IReadSession db, Guid workspaceId, string key, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/BumpKeyCounter.sql")]
    public static partial Task BumpKeyCounterAsync(this IWriteSession db, Guid workspaceId, string prefix, int number, CancellationToken ct);

    [SqlQuery("Tasks/EnsureProject.sql")]
    public static partial Task<Guid> EnsureProjectAsync(this IWriteSession db, Guid id, Guid workspaceId, string key, string name, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks/EnsureJiraPerson.sql")]
    public static partial Task<Guid> EnsureJiraPersonAsync(this IWriteSession db, Guid id, Guid workspaceId, string displayName, string? email,
        string jiraAccountId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/GetPersonJiraAccount.sql")]
    public static partial Task<string?> GetPersonJiraAccountAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/CountEnabled.sql")]
    public static partial Task<int> CountEnabledAsync(this IReadSession db, Guid workspaceId, string feature, CancellationToken ct);
}
