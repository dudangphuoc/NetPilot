namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record ReviewRow(Guid Id, Guid PrId, string Source, string Author, Guid? AuthorUserId, string Verdict, string Body, string Findings, string? HeadSha,
    long? GithubReviewId, DateTimeOffset SubmittedAt);
