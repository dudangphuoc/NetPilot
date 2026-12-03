using Copilot.Data;

namespace Copilot.Modules.Tasks.GitHub.Persistence;

public static partial class TasksGitHubSql
{
    [SqlQuery("Tasks_github/GetAppSettings.sql")]
    public static partial Task<AppSettingsRow?> GetAppSettingsAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Tasks_github/UpsertAppSettings.sql")]
    public static partial Task UpsertAppSettingsAsync(this IWriteSession db, byte[] privateKey, byte[] webhookSecret, byte[]? clientSecret, int keyVersion,
        Guid? updatedBy, DateTimeOffset now, string? appId, string? clientId, CancellationToken ct);

    [SqlQuery("Tasks_github/GetWorkspaceSettings.sql")]
    public static partial Task<WorkspaceSettingsRow?> GetWorkspaceSettingsAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Tasks_github/UpsertWorkspaceSettings.sql")]
    public static partial Task UpsertWorkspaceSettingsAsync(this IWriteSession db, Guid workspaceId, string mode, byte[]? token, string? tokenLogin,
        byte[]? webhookSecret, int keyVersion, Guid? updatedBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/UpsertInstallation.sql")]
    public static partial Task UpsertInstallationAsync(this IWriteSession db, Guid workspaceId, long installationId, string accountLogin, Guid? createdBy,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/UpsertRepo.sql")]
    public static partial Task<Guid> UpsertRepoAsync(this IWriteSession db, Guid id, Guid workspaceId, long? installationId, string owner, string name,
        string[] allowedMethods, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/ListRepos.sql")]
    public static partial Task<List<RepoRow>> ListReposAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Tasks_github/GetRepo.sql")]
    public static partial Task<RepoRow?> GetRepoAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_github/ClaimRepoSync.sql")]
    public static partial Task<RepoRefRow?> ClaimRepoSyncAsync(this IWriteSession db, DateTimeOffset now, Guid lease, CancellationToken ct);

    [SqlQuery("Tasks_github/ReleaseRepoSync.sql")]
    public static partial Task ReleaseRepoSyncAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid lease, DateTimeOffset nextSyncAt, CancellationToken ct);

    [SqlQuery("Tasks_github/InsertSyncRun.sql")]
    public static partial Task InsertSyncRunAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid repoId, string status, int prs, string? error,
        DateTimeOffset startedAt, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/TrimSyncRuns.sql")]
    public static partial Task TrimSyncRunsAsync(this IWriteSession db, Guid workspaceId, Guid repoId, CancellationToken ct);

    [SqlQuery("Tasks_github/FindReposByName.sql")]
    public static partial Task<List<RepoRefRow>> FindReposByNameAsync(this IReadSession db, long installationId, string owner, string name, CancellationToken ct);

    [SqlQuery("Tasks_github/FindWorkspaceReposByName.sql")]
    public static partial Task<List<RepoRefRow>> FindWorkspaceReposByNameAsync(this IReadSession db, Guid workspaceId, string owner, string name,
        CancellationToken ct);

    [SqlQuery("Tasks_github/UpsertPullRequests.sql")]
    public static partial Task UpsertPullRequestsAsync(this IWriteSession db, Guid workspaceId, Guid repoId, Guid[] ids, int[] numbers, string[] titles,
        string[] bodies, string[] headRefs, string[] baseRefs, string[] headShas, string[] states, bool[] drafts, bool?[] mergeables, string[] authorLogins,
        string[] urls, DateTimeOffset[] githubUpdatedAts, DateTimeOffset?[] mergedAts, DateTimeOffset?[] closedAts, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/ListPrsByNumbers.sql")]
    public static partial Task<List<PrRow>> ListPrsByNumbersAsync(this IReadSession db, Guid workspaceId, Guid repoId, int[] numbers, CancellationToken ct);

    [SqlQuery("Tasks_github/ListOpenPrs.sql")]
    public static partial Task<List<PrRow>> ListOpenPrsAsync(this IReadSession db, Guid workspaceId, Guid repoId, CancellationToken ct);

    [SqlQuery("Tasks_github/GetPr.sql")]
    public static partial Task<PrRow?> GetPrAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_github/UpdatePrDetail.sql")]
    public static partial Task UpdatePrDetailAsync(this IWriteSession db, Guid workspaceId, Guid id, string headSha, bool? mergeable, string checks,
        DateTimeOffset checksAt, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/SetChecksByHead.sql")]
    public static partial Task SetChecksByHeadAsync(this IWriteSession db, Guid workspaceId, Guid repoId, string headSha, string checks, DateTimeOffset eventAt,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/MarkPrMerged.sql")]
    public static partial Task MarkPrMergedAsync(this IWriteSession db, Guid workspaceId, Guid id, DateTimeOffset mergedAt, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/LinkAuto.sql")]
    public static partial Task<List<ItemPrLinkRow>> LinkAutoAsync(this IWriteSession db, Guid workspaceId, Guid[] itemIds, Guid[] prIds, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks_github/LinkManual.sql")]
    public static partial Task<bool> LinkManualAsync(this IWriteSession db, Guid workspaceId, Guid itemId, Guid prId, Guid userId, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks_github/UnlinkPr.sql")]
    public static partial Task<int> UnlinkPrAsync(this IWriteSession db, Guid workspaceId, Guid itemId, Guid prId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/LinkedItems.sql")]
    public static partial Task<List<ItemPrLinkRow>> LinkedItemsAsync(this IReadSession db, Guid workspaceId, Guid[] prIds, CancellationToken ct);

    [SqlQuery("Tasks_github/ListItemPrs.sql")]
    public static partial Task<List<TaskPrRow>> ListItemPrsAsync(this IReadSession db, Guid workspaceId, Guid itemId, CancellationToken ct);

    [SqlQuery("Tasks_github/ListWorkspacePrs.sql")]
    public static partial Task<List<TaskPrRow>> ListWorkspacePrsAsync(this IReadSession db, Guid workspaceId, string state, int limit, CancellationToken ct);

    [SqlQuery("Tasks_github/ListMergedPrs.sql")]
    public static partial Task<List<TaskPrRow>> ListMergedPrsAsync(this IReadSession db, Guid workspaceId, DateTimeOffset from, DateTimeOffset to,
        CancellationToken ct);

    [SqlQuery("Tasks_github/InsertSiteReview.sql")]
    public static partial Task InsertSiteReviewAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid prId, string author, Guid authorUserId, string verdict,
        string body, string findings, string headSha, long? githubReviewId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/UpsertGitHubReviews.sql")]
    public static partial Task<List<ReviewUpsertRow>> UpsertGitHubReviewsAsync(this IWriteSession db, Guid workspaceId, Guid prId, Guid[] ids, string[] authors,
        string[] verdicts, string[] bodies, string[] headShas, long[] githubReviewIds, DateTimeOffset[] submittedAts, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/ListReviews.sql")]
    public static partial Task<List<ReviewRow>> ListReviewsAsync(this IReadSession db, Guid workspaceId, Guid prId, CancellationToken ct);

    [SqlQuery("Tasks_github/InsertMerge.sql")]
    public static partial Task<MergeRecordRow?> InsertMergeAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid prId, string headSha,
        string mergedByLogin, DateTimeOffset mergedAt, CancellationToken ct);

    [SqlQuery("Tasks_github/InsertMergeIntent.sql")]
    public static partial Task<int> InsertMergeIntentAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid prId, string method, string headSha,
        Guid mergedByUser, string mergedByLogin, DateTimeOffset now, DateTimeOffset staleBefore, CancellationToken ct);

    [SqlQuery("Tasks_github/CompleteMerge.sql")]
    public static partial Task<int> CompleteMergeAsync(this IWriteSession db, Guid workspaceId, Guid id, string mergeSha, DateTimeOffset mergedAt,
        CancellationToken ct);

    [SqlQuery("Tasks_github/FillMergeSha.sql")]
    public static partial Task FillMergeShaAsync(this IWriteSession db, Guid workspaceId, Guid id, string mergeSha, CancellationToken ct);

    [SqlQuery("Tasks_github/DropMergeIntent.sql")]
    public static partial Task DropMergeIntentAsync(this IWriteSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_github/UpsertUserToken.sql")]
    public static partial Task UpsertUserTokenAsync(this IWriteSession db, Guid userId, string login, byte[] tokens, int keyVersion, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks_github/GetUserToken.sql")]
    public static partial Task<UserTokenRow?> GetUserTokenAsync(this IReadSession db, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks_github/LockUserToken.sql")]
    public static partial Task<UserTokenRow?> LockUserTokenAsync(this IWriteSession db, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks_github/InsertUserLogin.sql")]
    public static partial Task InsertUserLoginAsync(this IWriteSession db, Guid id, Guid userId, byte[] deviceCode, int keyVersion, int intervalSeconds,
        DateTimeOffset nextPollAt, DateTimeOffset expiresAt, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/GetUserLogin.sql")]
    public static partial Task<UserLoginRow?> GetUserLoginAsync(this IReadSession db, Guid id, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks_github/SetUserLoginPoll.sql")]
    public static partial Task SetUserLoginPollAsync(this IWriteSession db, Guid id, Guid userId, int intervalSeconds, DateTimeOffset nextPollAt,
        CancellationToken ct);

    [SqlQuery("Tasks_github/DeleteUserLogins.sql")]
    public static partial Task DeleteUserLoginsAsync(this IWriteSession db, Guid userId, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/InsertDelivery.sql")]
    public static partial Task InsertDeliveryAsync(this IWriteSession db, Guid id, string deliveryId, string eventName, string payload, DateTimeOffset now,
        Guid? workspaceId, CancellationToken ct);

    [SqlQuery("Tasks_github/ClaimDelivery.sql")]
    public static partial Task<DeliveryRow?> ClaimDeliveryAsync(this IWriteSession db, DateTimeOffset now, Guid lease, CancellationToken ct);

    [SqlQuery("Tasks_github/FinishDelivery.sql")]
    public static partial Task FinishDeliveryAsync(this IWriteSession db, Guid id, Guid lease, string? error, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/FailDelivery.sql")]
    public static partial Task FailDeliveryAsync(this IWriteSession db, Guid id, Guid lease, string error, DateTimeOffset nextAt, CancellationToken ct);

    [SqlQuery("Tasks_github/PurgeDeliveries.sql")]
    public static partial Task PurgeDeliveriesAsync(this IWriteSession db, DateTimeOffset before, CancellationToken ct);

    [SqlQuery("Tasks/FindItemsByKeys.sql")]
    public static partial Task<List<ItemRefRow>> FindItemsByKeysAsync(this IReadSession db, Guid workspaceId, string[] keys, CancellationToken ct);

    [SqlQuery("Tasks/ListItemRefs.sql")]
    public static partial Task<List<ItemRefRow>> ListItemRefsAsync(this IReadSession db, Guid workspaceId, Guid[] ids, CancellationToken ct);
}
