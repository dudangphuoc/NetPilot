using Copilot.Data;

namespace Copilot.Modules.Runs.Persistence;

/// <summary>Typed SQL for threads, message trees and run links (Sql/Runs/Threads).</summary>
public static partial class ThreadsSql
{
    [SqlQuery("Runs/Threads/InsertThread.sql")]
    public static partial Task InsertThreadAsync(this IWriteSession db, Guid id, Guid? workspaceId, Guid userId, string agent, string title, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Threads/GetThread.sql")]
    public static partial Task<ThreadRow?> GetThreadAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Runs/Threads/TouchThread.sql")]
    public static partial Task TouchThreadAsync(this IWriteSession db, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Threads/ListThreads.sql")]
    public static partial Task<List<ThreadRow>> ListThreadsAsync(this IReadSession db, Guid? workspaceId, Guid userId, string? query, int limit, CancellationToken ct);

    [SqlQuery("Runs/Threads/UpdateThread.sql")]
    public static partial Task<int> UpdateThreadAsync(this IWriteSession db, Guid id, Guid userId, string? title, bool? pinned, bool delete, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Threads/InsertMessage.sql")]
    public static partial Task InsertMessageAsync(this IWriteSession db, Guid id, Guid threadId, Guid? parentId, string role, string text, string? runId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Threads/ListMessages.sql")]
    public static partial Task<List<MessageRow>> ListMessagesAsync(this IReadSession db, Guid threadId, CancellationToken ct);

    [SqlQuery("Runs/Threads/InsertThreadRun.sql")]
    public static partial Task InsertThreadRunAsync(this IWriteSession db, string runId, Guid threadId, Guid userMessageId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Threads/GetThreadRun.sql")]
    public static partial Task<ThreadRunRow?> GetThreadRunAsync(this IReadSession db, string runId, CancellationToken ct);

    [SqlQuery("Runs/Threads/AnswerExists.sql")]
    public static partial Task<bool> AnswerExistsAsync(this IReadSession db, string runId, CancellationToken ct);

    [SqlQuery("Runs/Threads/GetMessage.sql")]
    public static partial Task<MessageRow?> GetMessageAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Runs/Threads/UpsertFeedback.sql")]
    public static partial Task UpsertFeedbackAsync(this IWriteSession db, Guid messageId, Guid userId, Guid? workspaceId, short rating, string reason,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Threads/ListFeedback.sql")]
    public static partial Task<List<FeedbackRow>> ListFeedbackAsync(this IReadSession db, Guid workspaceId, short? rating, int limit, CancellationToken ct);

    [SqlQuery("Runs/Threads/InsertCompaction.sql")]
    public static partial Task<int> InsertCompactionAsync(this IWriteSession db, Guid id, Guid threadId, Guid uptoMessageId, Guid? workspaceId, Guid requestedBy,
        string trigger, string instructions, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Threads/ListCompactions.sql")]
    public static partial Task<List<CompactionRow>> ListCompactionsAsync(this IReadSession db, Guid threadId, CancellationToken ct);

    [SqlQuery("Runs/Threads/ClaimCompaction.sql")]
    public static partial Task<ClaimedCompaction?> ClaimCompactionAsync(this IWriteSession db, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Threads/FinishCompaction.sql")]
    public static partial Task FinishCompactionAsync(this IWriteSession db, Guid id, string status, string summary, int messages, long tokensBefore,
        long tokensAfter, string model, string error, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Threads/ThreadRunStats.sql")]
    public static partial Task<List<RunStatRow>> ThreadRunStatsAsync(this IReadSession db, Guid threadId, CancellationToken ct);

    [SqlQuery("Runs/Threads/ThreadActivity.sql")]
    public static partial Task<List<ActivityRow>> ThreadActivityAsync(this IReadSession db, Guid threadId, CancellationToken ct);

    [SqlQuery("Runs/Threads/AutoTitle.sql")]
    public static partial Task<int> AutoTitleAsync(this IWriteSession db, Guid id, string title, string old, CancellationToken ct);

    [SqlQuery("Runs/Threads/LastStep.sql")]
    public static partial Task<LastStepRow?> LastStepAsync(this IReadSession db, string runId, CancellationToken ct);
}
