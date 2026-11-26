namespace Copilot.Modules.Runs.Persistence;

/// <summary>A 👍/👎 vote with the answer it rates and the question before it.</summary>
public sealed record FeedbackRow(Guid MessageId, Guid ThreadId, short Rating, string Reason, string Question, string Answer, string Agent, Guid UserId,
    DateTimeOffset UpdatedAt);
