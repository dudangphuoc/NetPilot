namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record ReviewUpsertRow(long GithubReviewId, bool Inserted);
