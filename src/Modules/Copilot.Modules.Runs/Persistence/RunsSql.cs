using Copilot.Data;
using Copilot.Harness;

namespace Copilot.Modules.Runs.Persistence;

/// <summary>Typed SQL for runs, events and approvals (Sql/Runs).</summary>
public static partial class RunsSql
{
    [SqlQuery("Runs/UpsertRun.sql")]
    public static partial Task UpsertRunAsync(this IWriteSession db, string id, Guid? workspaceId, Guid? userId, string threadId, string agent, int agentVersion,
        RunStatus status, string checkpoint, long inputTokens, long outputTokens, DateTimeOffset now, CancellationToken ct);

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
    public static partial Task<List<RunRow>> ListRunsAsync(this IReadSession db, Guid? workspaceId, Guid? userId, RunStatus? status, int limit, CancellationToken ct);

    [SqlQuery("Runs/InsertApproval.sql")]
    public static partial Task InsertApprovalAsync(this IWriteSession db, string id, string runId, Guid? workspaceId, string callId, string tool, string args, string rule,
        DateTimeOffset now, CancellationToken ct);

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

    [SqlQuery("Runs/StaleRunning.sql")]
    public static partial Task<List<StaleRunRow>> StaleRunningAsync(this IReadSession db, DateTimeOffset before, CancellationToken ct);
}
