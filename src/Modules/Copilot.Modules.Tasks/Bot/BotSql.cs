using Copilot.Data;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Bot;

public static partial class BotSql
{
    [SqlQuery("Tasks/BotProjectGet.sql")]
    public static partial Task<BotProjectRow?> BotProjectGetAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/BotSetUser.sql")]
    public static partial Task BotSetUserAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid botUserId, CancellationToken ct);

    [SqlQuery("Tasks/BotSetThread.sql")]
    public static partial Task BotSetThreadAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid botThreadId, CancellationToken ct);

    [SqlQuery("Tasks/BotJobList.sql")]
    public static partial Task<List<BotJobRow>> BotJobListAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/BotJobUpsert.sql")]
    public static partial Task BotJobUpsertAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid projectId, string kind, string cron, string timezone,
        bool enabled, string settings, DateTimeOffset? nextRunAt, Guid updatedBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/BotJobSettings.sql")]
    public static partial Task<string?> BotJobSettingsAsync(this IReadSession db, Guid workspaceId, Guid projectId, string kind, CancellationToken ct);

    [SqlQuery("Tasks/BotJobClaim.sql")]
    public static partial Task<BotJobClaimRow?> BotJobClaimAsync(this IWriteSession db, DateTimeOffset now, Guid lease, CancellationToken ct);

    [SqlQuery("Tasks/BotJobRelease.sql")]
    public static partial Task BotJobReleaseAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid lease, DateTimeOffset? nextRunAt, CancellationToken ct);

    [SqlQuery("Tasks/BotJobSetLastRun.sql")]
    public static partial Task BotJobSetLastRunAsync(this IWriteSession db, Guid workspaceId, Guid id, string lastRunId, CancellationToken ct);

    [SqlQuery("Tasks/BotRunInsert.sql")]
    public static partial Task BotRunInsertAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid projectId, Guid? jobId, string kind, string trigger,
        Guid? startedBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/BotRunTrim.sql")]
    public static partial Task BotRunTrimAsync(this IWriteSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/BotRunGet.sql")]
    public static partial Task<BotRunRow?> BotRunGetAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Tasks/BotRunList.sql")]
    public static partial Task<List<BotRunRow>> BotRunListAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/BotRunUpdate.sql")]
    public static partial Task BotRunUpdateAsync(this IWriteSession db, Guid workspaceId, Guid id, string status, string? runId, Guid? messageId, string? error,
        CancellationToken ct);

    [SqlQuery("Iam/BotInsertUser.sql")]
    public static partial Task BotInsertUserAsync(this IWriteSession db, Guid id, string email, string name, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/BotWorkspaceLive.sql")]
    public static partial Task<bool> BotWorkspaceLiveAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Runs/BotInsertThread.sql")]
    public static partial Task BotInsertThreadAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid userId, string agent, string title, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Runs/BotInsertMessage.sql")]
    public static partial Task BotInsertMessageAsync(this IWriteSession db, Guid id, Guid threadId, Guid? parentId, string role, string text, string? runId,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/BotInsertThreadRun.sql")]
    public static partial Task BotInsertThreadRunAsync(this IWriteSession db, string runId, Guid threadId, Guid userMessageId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/BotTouchThread.sql")]
    public static partial Task BotTouchThreadAsync(this IWriteSession db, Guid workspaceId, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/BotRunAnswers.sql")]
    public static partial Task<List<BotAnswerRow>> BotRunAnswersAsync(this IReadSession db, Guid workspaceId, Guid threadId, Guid[] messageIds, CancellationToken ct);
}
