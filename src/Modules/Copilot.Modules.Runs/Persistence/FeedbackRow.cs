namespace Copilot.Modules.Runs.Persistence;

public sealed record FeedbackRow(Guid MessageId, Guid ThreadId, short Rating, string Reason, string Question, string Answer, string Agent, Guid UserId,
    DateTimeOffset UpdatedAt);
