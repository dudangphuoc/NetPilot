using Copilot.Data;

namespace Copilot.Modules.Evals.Persistence;

/// <summary>Typed SQL for eval cases and runs (Sql/Evals).</summary>
public static partial class EvalsSql
{
    [SqlQuery("Evals/UpsertCase.sql")]
    public static partial Task UpsertCaseAsync(this IWriteSession db, Guid id, Guid workspaceId, string name, string agent, string input, string criteria,
        Guid? sourceMessageId, DateTimeOffset now, string suite, string history, CancellationToken ct);

    [SqlQuery("Evals/ListCases.sql")]
    public static partial Task<List<CaseRow>> ListCasesAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Evals/DeleteCase.sql")]
    public static partial Task<int> DeleteCaseAsync(this IWriteSession db, Guid workspaceId, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Evals/InsertRun.sql")]
    public static partial Task InsertRunAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid startedBy, int total, DateTimeOffset now, string model,
        string suite, int repeats, CancellationToken ct);

    [SqlQuery("Evals/ProgressRun.sql")]
    public static partial Task ProgressRunAsync(this IWriteSession db, Guid workspaceId, Guid id, int passed, string results, CancellationToken ct);

    [SqlQuery("Evals/FinishRun.sql")]
    public static partial Task FinishRunAsync(this IWriteSession db, Guid workspaceId, Guid id, string status, int passed, string results, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Evals/ListRuns.sql")]
    public static partial Task<List<EvalRunRow>> ListRunsAsync(this IReadSession db, Guid workspaceId, int limit, CancellationToken ct);

    [SqlQuery("Evals/RunningCount.sql")]
    public static partial Task<int> RunningCountAsync(this IReadSession db, Guid workspaceId, DateTimeOffset since, CancellationToken ct);
}
