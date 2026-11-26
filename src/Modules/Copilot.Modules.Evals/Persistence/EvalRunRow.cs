namespace Copilot.Modules.Evals.Persistence;

/// <summary>One suite run; Results is the jsonb as text (CaseResult[]).</summary>
public sealed record EvalRunRow(Guid Id, string Status, int Total, int Passed, string Results, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt);
