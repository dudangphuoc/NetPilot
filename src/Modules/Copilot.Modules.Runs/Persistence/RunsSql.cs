using Copilot.Data;
using Copilot.Harness;

namespace Copilot.Modules.Runs.Persistence;

/// <summary>Typed SQL for runs, events and approvals (Sql/Runs).</summary>
public static partial class RunsSql
{
    [SqlQuery("Runs/UpsertRun.sql")]
    public static partial Task UpsertRunAsync(this IWriteSession db, string id, Guid? workspaceId, Guid? userId, string threadId, string agent, int agentVersion,
        RunStatus status, string checkpoint, long inputTokens, long outputTokens, long costMicros, string environment, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/TokensSince.sql")]
    public static partial Task<long> TokensSinceAsync(this IReadSession db, Guid workspaceId, string environment, DateTimeOffset since, CancellationToken ct);

    [SqlQuery("Runs/LoadCheckpoint.sql")]
    public static partial Task<string?> LoadCheckpointAsync(this IReadSession db, string id, CancellationToken ct);

    [SqlQuery("Runs/GetRun.sql")]
    public static partial Task<RunRow?> GetRunAsync(this IReadSession db, string id, CancellationToken ct);

    [SqlQuery("Runs/Heartbeat.sql")]
    public static partial Task HeartbeatAsync(this IWriteSession db, string id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/InsertEvent.sql")]
    public static partial Task InsertEventAsync(this IWriteSession db, string runId, long seq, DateTimeOffset at, string type, string payload, CancellationToken ct);

    [SqlQuery("Runs/ListEvents.sql")]
    public static partial Task<List<RunEventRow>> ListEventsAsync(this IReadSession db, string runId, long afterSeq, CancellationToken ct);

    [SqlQuery("Runs/ListRuns.sql")]
    public static partial Task<List<RunRow>> ListRunsAsync(this IReadSession db, Guid? workspaceId, Guid? userId, RunStatus? status, string scope, int limit,
        CancellationToken ct);

    [SqlQuery("Runs/ListThreadRuns.sql")]
    public static partial Task<List<RunRow>> ListThreadRunsAsync(this IReadSession db, Guid threadId, CancellationToken ct);

    [SqlQuery("Runs/InsertApproval.sql")]
    public static partial Task InsertApprovalAsync(this IWriteSession db, string id, string runId, Guid? workspaceId, string callId, string tool, string args, string rule,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/GetApprovalDecision.sql")]
    public static partial Task<ApprovalDecisionRow?> GetApprovalDecisionAsync(this IReadSession db, string id, CancellationToken ct);

    [SqlQuery("Runs/ExpireApproval.sql")]
    public static partial Task ExpireApprovalAsync(this IWriteSession db, string id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/ListMyMcpApprovals.sql")]
    public static partial Task<List<McpApprovalRow>> ListMyMcpApprovalsAsync(this IReadSession db, Guid userId, CancellationToken ct);

    [SqlQuery("Runs/GetApproval.sql")]
    public static partial Task<ApprovalRow?> GetApprovalAsync(this IReadSession db, string id, CancellationToken ct);

    [SqlQuery("Runs/DecideApproval.sql")]
    public static partial Task<int> DecideApprovalAsync(this IWriteSession db, string id, ApprovalStatus status, Guid? decidedBy, string? argsOverride, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/ListApprovals.sql")]
    public static partial Task<List<ApprovalRow>> ListApprovalsAsync(this IReadSession db, string runId, CancellationToken ct);

    [SqlQuery("Runs/ListApprovals.Workspace.sql")]
    public static partial Task<List<ApprovalRow>> ListWorkspaceApprovalsAsync(this IReadSession db, Guid workspaceId, ApprovalStatus? status, int limit, CancellationToken ct);

    [SqlQuery("Runs/MaxEventSeq.sql")]
    public static partial Task<long> MaxEventSeqAsync(this IReadSession db, string runId, CancellationToken ct);

    [SqlQuery("Runs/NotifyCancel.sql")]
    public static partial Task NotifyCancelAsync(this IWriteSession db, string runId, CancellationToken ct);

    [SqlQuery("Runs/UncompactedRuns.sql")]
    public static partial Task<List<StaleRunRow>> UncompactedRunsAsync(this IReadSession db, DateTimeOffset before, int limit, CancellationToken ct);

    [SqlQuery("Runs/CompactEvents.sql")]
    public static partial Task<long> CompactEventsAsync(this IWriteSession db, string runId, CancellationToken ct);

    [SqlQuery("Runs/MarkEventsCompacted.sql")]
    public static partial Task MarkEventsCompactedAsync(this IWriteSession db, string runId, DateTimeOffset at, CancellationToken ct);

    [SqlQuery("Runs/StaleRunning.sql")]
    public static partial Task<List<StaleRunRow>> StaleRunningAsync(this IReadSession db, DateTimeOffset before, CancellationToken ct);

    [SqlQuery("Runs/RunUsage.sql")]
    public static partial Task<List<UsageRow>> RunUsageAsync(this IReadSession db, Guid workspaceId, DateTimeOffset since, Guid? userId, CancellationToken ct);

    [SqlQuery("Runs/Queue/EnqueueRun.sql")]
    public static partial Task EnqueueRunAsync(this IWriteSession db, Guid id, string runId, string kind, string payload, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Queue/ClaimRuns.sql")]
    public static partial Task<List<QueueRow>> ClaimRunsAsync(this IWriteSession db, string node, int limit, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Queue/FinishJob.sql")]
    public static partial Task FinishJobAsync(this IWriteSession db, Guid id, string state, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Queue/FailNodeJobs.sql")]
    public static partial Task FailNodeJobsAsync(this IWriteSession db, string node, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Runs/Queue/QueuedFor.sql")]
    public static partial Task<int> QueuedForAsync(this IReadSession db, string runId, CancellationToken ct);

    [SqlQuery("Runs/PublicStats.sql")]
    public static partial Task<PublicStatsRow?> PublicStatsAsync(this IReadSession db, DateTimeOffset since, CancellationToken ct);

    [SqlQuery("Runs/RunsByHour.sql")]
    public static partial Task<List<HourCountRow>> RunsByHourAsync(this IReadSession db, DateTimeOffset since, CancellationToken ct);
}
