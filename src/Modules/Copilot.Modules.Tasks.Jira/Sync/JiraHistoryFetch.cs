using Copilot.Modules.Tasks.Jira.Client;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraHistoryFetch(JiraClient client)
{
    private Dictionary<string, string>? categories;

    public async Task<JiraIssue> CompleteAsync(JiraIssue issue, CancellationToken ct)
    {
        var changes = await client.StatusChangesAsync(issue.Id, ct);
        if (changes.Count == 0) return issue;
        categories ??= await client.StatusCategoriesAsync(ct);
        List<JiraStatusChange> ordered = [with(capacity: changes.Count)];
        string? previous = null;
        foreach (var change in changes.OrderBy(c => c.At))
        {
            var from = Category(issue, change.From) ?? previous ?? "todo";
            var to = Category(issue, change.To) ?? from;
            ordered.Add(change with { FromCategory = from, ToCategory = to });
            previous = to;
        }
        return issue with { History = ordered };
    }

    private string? Category(JiraIssue issue, string? status) =>
        status is null ? null
        : string.Equals(status, issue.Fields[JiraField.Status], StringComparison.OrdinalIgnoreCase) ? issue.StatusCategory
        : categories!.GetValueOrDefault(status);
}
