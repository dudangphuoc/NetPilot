namespace Copilot.Modules.Evals.Persistence;

public sealed record EvalRunRow(Guid Id, string Status, int Total, int Passed, string Results, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt,
    string Model, string Suite, int Repeats);
