namespace Copilot.Modules.Evals.Persistence;

public sealed record CaseRow(Guid Id, string Name, string Agent, string Input, string Criteria, Guid? SourceMessageId, DateTimeOffset UpdatedAt,
    string Suite, string History);
