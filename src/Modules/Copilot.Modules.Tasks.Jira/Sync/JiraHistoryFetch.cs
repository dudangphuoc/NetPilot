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
        var ordered = changes.OrderBy(c => c.At).Select(c => c with { FromCategory = Category(issue, c.From), ToCategory = Category(issue, c.To) });
        return issue with { History = [.. ordered] };
    }

    private string Category(JiraIssue issue, string? status) =>
        status is null ? "todo"
        : string.Equals(status, issue.Fields[JiraField.Status], StringComparison.OrdinalIgnoreCase) ? issue.StatusCategory
        : categories!.GetValueOrDefault(status, "todo");
}
