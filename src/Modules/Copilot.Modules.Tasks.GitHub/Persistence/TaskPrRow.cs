namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record TaskPrRow(Guid Id, Guid RepoId, string Owner, string Name, int Number, string Title, string HeadRef, string HeadSha, string State, bool Draft,
    bool? Mergeable, string Checks, string AuthorLogin, string Url, string LinkedBy, string? MergeVia, string? MergeMethod, string? MergedByLogin,
    DateTimeOffset? MergedAt, int ReviewRounds, int ChangesRounds, DateTimeOffset GithubUpdatedAt);
