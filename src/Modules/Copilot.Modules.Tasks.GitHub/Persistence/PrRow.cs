namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record PrRow(Guid Id, Guid RepoId, string Owner, string Name, int Number, string Title, string Body, string HeadRef, string BaseRef, string HeadSha,
    string State, bool Draft, bool? Mergeable, string Checks, string AuthorLogin, string Url, DateTimeOffset GithubUpdatedAt, DateTimeOffset? MergedAt,
    DateTimeOffset? ClosedAt, DateTimeOffset SyncedAt);
