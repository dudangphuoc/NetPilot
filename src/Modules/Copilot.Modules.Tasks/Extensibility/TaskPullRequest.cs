namespace Copilot.Modules.Tasks.Extensibility;

public sealed record TaskPullRequest(string Repo, int Number, string Title, string Url, string AuthorLogin, DateTimeOffset? MergedAt, int ReviewRounds,
    int ChangesRequestedRounds);
