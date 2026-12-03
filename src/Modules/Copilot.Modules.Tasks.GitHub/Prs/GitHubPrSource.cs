using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.Prs;

public sealed class GitHubPrSource(IReadSession db) : ITaskPrSource
{
    public async ValueTask<IReadOnlyList<TaskPullRequest>> ListMergedAsync(Guid workspaceId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct) =>
        [.. (await db.ListMergedPrsAsync(workspaceId, from, to, ct)).Select(Of)];

    public async ValueTask<IReadOnlyList<TaskPullRequest>> ListForItemAsync(Guid workspaceId, Guid itemId, CancellationToken ct) =>
        [.. (await db.ListItemPrsAsync(workspaceId, itemId, ct)).Select(Of)];

    private static TaskPullRequest Of(TaskPrRow p) =>
        new($"{p.Owner}/{p.Name}", p.Number, p.Title, p.Url, p.AuthorLogin, p.MergedAt, p.ReviewRounds, p.ChangesRounds);
}
