using System.Text.RegularExpressions;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed partial class JiraManualPull(JiraTransactions tx, JiraClientFactory clients, JiraRunner runner)
{
    public const int MaxLinks = 500;
    private const int Batch = 50;

    public async Task<JiraPullResult> PullAsync(Guid workspaceId, IReadOnlyList<JiraPullLinkRow> links, CancellationToken ct)
    {
        var tally = new JiraTally();
        var found = 0;
        foreach (var group in links.GroupBy(l => l.ConnectionId))
        {
            var connection = await tx.ReadAsync(db => db.GetConnectionAsync(workspaceId, group.Key, ct));
            if (connection is null) continue;
            foreach (var chunk in group.Chunk(Batch)) found += await BatchAsync(connection, chunk, tally, ct);
        }
        return new JiraPullResult(links.Count, tally.Updated, tally.Unchanged, tally.Failed, links.Count - found, tally.Error());
    }

    private async Task<int> BatchAsync(JiraConnectionRow connection, JiraPullLinkRow[] chunk, JiraTally tally, CancellationToken ct)
    {
        HashSet<string> ids = [.. chunk.Select(l => l.JiraId).Where(id => Numeric().IsMatch(id))];
        if (ids.Count == 0) return 0;
        var client = clients.Open(connection);
        var (jql, fields, seen, token) = ($"id in ({string.Join(", ", ids)})", JiraField.RequestedWith(connection.StoryPointField), 0, (string?)null);
        do
        {
            var page = await client.SearchAsync(jql, token, fields, Batch, ct);
            foreach (var raw in page.Issues)
            {
                if (JiraIssueParser.Text(raw, "id") is not { } id || !ids.Remove(id)) continue;
                seen++;
                await runner.ApplyAsync(client, connection, raw, true, tally, ct);
            }
            token = page.NextPageToken;
        }
        while (token is not null && ids.Count > 0);
        return seen;
    }

    [GeneratedRegex("^[0-9]{1,20}$")]
    private static partial Regex Numeric();
}
