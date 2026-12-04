using Copilot.Data;

namespace Copilot.Modules.Tasks.History.Persistence;

public static partial class HistorySql
{
    [SqlQuery("Tasks_History/InsertEntry.sql")]
    public static partial Task InsertEntryAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid? projectId, Guid? itemId, string kind, string refJson,
        string body, Guid? authorPersonId, Guid? authorUserId, DateTimeOffset at, bool editable, CancellationToken ct);

    [SqlQuery("Tasks_History/GetEntry.sql")]
    public static partial Task<EntryRow?> GetEntryAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_History/LockEntry.sql")]
    public static partial Task<EntryRow?> LockEntryAsync(this IWriteSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_History/ListTimeline.sql")]
    public static partial Task<List<EntryRow>> ListTimelineAsync(this IReadSession db, Guid workspaceId, Guid? projectId, Guid? itemId, string? kind,
        Guid? beforeId, int limit, CancellationToken ct);

    [SqlQuery("Tasks_History/SearchEntries.sql")]
    public static partial Task<List<EntryRow>> SearchEntriesAsync(this IReadSession db, Guid workspaceId, Guid? projectId, string query, int limit,
        CancellationToken ct);

    [SqlQuery("Tasks_History/UpdateEntryBody.sql")]
    public static partial Task<int> UpdateEntryBodyAsync(this IWriteSession db, Guid workspaceId, Guid id, int revision, string body, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks_History/InsertEntryRevision.sql")]
    public static partial Task InsertEntryRevisionAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid entryId, int revision, string body, Guid? editedBy,
        DateTimeOffset editedAt, CancellationToken ct);

    [SqlQuery("Tasks_History/ListEntryRevisions.sql")]
    public static partial Task<List<EntryRevisionRow>> ListEntryRevisionsAsync(this IReadSession db, Guid workspaceId, Guid entryId, CancellationToken ct);

    [SqlQuery("Tasks_History/ListEntriesInRange.sql")]
    public static partial Task<List<EntryRow>> ListEntriesInRangeAsync(this IReadSession db, Guid workspaceId, Guid? projectId, string kind,
        DateTimeOffset? rangeFrom, DateTimeOffset rangeTo, int limit, CancellationToken ct);

    [SqlQuery("Tasks_History/ListTouchedTasks.sql")]
    public static partial Task<List<ReleaseTaskRow>> ListTouchedTasksAsync(this IReadSession db, Guid workspaceId, Guid? projectId, DateTimeOffset? rangeFrom,
        DateTimeOffset rangeTo, int limit, CancellationToken ct);

    [SqlQuery("Tasks_History/UpsertReleaseDraft.sql")]
    public static partial Task<Guid> UpsertReleaseDraftAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid? projectId, string version, string title,
        string body, string prRefs, string itemRefs, string manualNotes, DateTimeOffset? rangeFrom, DateTimeOffset rangeTo, Guid? userId, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks_History/GetRelease.sql")]
    public static partial Task<ReleaseRow?> GetReleaseAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_History/LockRelease.sql")]
    public static partial Task<ReleaseRow?> LockReleaseAsync(this IWriteSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_History/LastPublishedRelease.sql")]
    public static partial Task<ReleaseRow?> LastPublishedReleaseAsync(this IReadSession db, Guid workspaceId, Guid? projectId, CancellationToken ct);

    [SqlQuery("Tasks_History/LatestPublishedVersion.sql")]
    public static partial Task<ReleaseRow?> LatestPublishedVersionAsync(this IReadSession db, Guid workspaceId, Guid? projectId, string version,
        CancellationToken ct);

    [SqlQuery("Tasks_History/PublishRelease.sql")]
    public static partial Task<int?> PublishReleaseAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid? userId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_History/ListReleases.sql")]
    public static partial Task<List<ReleaseRow>> ListReleasesAsync(this IReadSession db, Guid workspaceId, Guid? projectId, string? version, int limit,
        CancellationToken ct);

    [SqlQuery("Tasks_History/LatestReleasesForItems.sql")]
    public static partial Task<List<Copilot.Modules.Tasks.Extensibility.TaskItemRelease>> LatestReleasesForItemsAsync(this IReadSession db, Guid workspaceId,
        Guid projectId, Guid[] itemIds, CancellationToken ct);

    [SqlQuery("Tasks_History/ListReleasesForItem.sql")]
    public static partial Task<List<ItemReleaseRow>> ListReleasesForItemAsync(this IReadSession db, Guid workspaceId, Guid itemId, int limit, CancellationToken ct);

    [SqlQuery("Tasks/GetHistoryProjectKey.sql")]
    public static partial Task<string?> GetHistoryProjectKeyAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/ListHistoryPeople.sql")]
    public static partial Task<List<HistoryPersonRow>> ListHistoryPeopleAsync(this IReadSession db, Guid workspaceId, Guid[] ids, CancellationToken ct);

    [SqlQuery("Tasks_History/ListKnowledgePending.sql")]
    public static partial Task<List<KnowledgePendingRow>> ListKnowledgePendingAsync(this IReadSession db, Guid[] workspaceIds, int limit, CancellationToken ct);

    [SqlQuery("Tasks_History/ListKnowledgeMonth.sql")]
    public static partial Task<List<KnowledgeEntryRow>> ListKnowledgeMonthAsync(this IReadSession db, Guid workspaceId, Guid? projectId, DateTimeOffset monthFrom,
        DateTimeOffset monthTo, int limit, CancellationToken ct);

    [SqlQuery("Tasks_History/MarkKnowledgePushed.sql")]
    public static partial Task MarkKnowledgePushedAsync(this IWriteSession db, Guid workspaceId, Guid[] ids, int[] revisions, CancellationToken ct);
}
