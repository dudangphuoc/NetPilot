namespace Copilot.Modules.Evals.Persistence;

/// <summary>An eval case; Criteria is the jsonb as text (EvalCriteria), History earlier turns as a jsonb string array.
/// </summary>
public sealed record CaseRow(Guid Id, string Name, string Agent, string Input, string Criteria, Guid? SourceMessageId, DateTimeOffset UpdatedAt,
    string Suite, string History);
