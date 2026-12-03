namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed record GitHubReview(long Id, string Login, string Verdict, string Body, string CommitId, DateTimeOffset SubmittedAt);
