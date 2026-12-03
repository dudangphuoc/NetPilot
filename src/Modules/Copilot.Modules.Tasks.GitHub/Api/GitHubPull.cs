namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed record GitHubPull(long Id, int Number, string Title, string Body, string HeadRef, string BaseRef, string HeadSha, string State, bool Draft,
    bool? Mergeable, string AuthorLogin, string Url, DateTimeOffset UpdatedAt, DateTimeOffset? MergedAt, DateTimeOffset? ClosedAt, string? MergedBy);
