using System.Text.Json;
using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Global;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed partial class JiraKeyPull(JiraTransactions tx, JiraClientFactory clients, JiraRunner runner, SecretBox box)
{
    public const int MaxKeys = 50;
    private static readonly string[] Fields = [.. JiraField.Requested, "*navigable"];

    public static List<string> ParseKeys(string text, int max = MaxKeys)
    {
        List<string> keys = [.. Separator().Split(text.ToUpperInvariant()).Where(k => k.Length > 0).Distinct(StringComparer.Ordinal)];
        var bad = keys.Where(k => !IssueKey().IsMatch(k)).ToList();
        if (keys.Count == 0 || keys.Count > max || bad.Count > 0)
            throw new ValidationException(new Dictionary<string, string>
            {
                ["keys"] = bad.Count > 0 ? $"Not Jira issue keys: {string.Join(", ", bad.Take(5))}" : $"1–{max} issue keys such as PS-1842, separated by commas",
            });
        return keys;
    }

    public async Task<JiraKeyPullResult> PullAsync(Guid globalId, JiraConnectionRow? target, IReadOnlyList<string> keys, CancellationToken ct)
    {
        var g = await tx.ReadAsync(db => db.GlobalGetAsync(globalId, ct)) ?? throw SaveGlobalJiraConnectionCommandHandler.NotFound();
        var client = clients.Create(g.BaseUrl, g.AuthEmail, box.Open(g.Secret, g.KeyVersion, GlobalIntegrations.OwnerId));
        var (tally, missing) = (new JiraTally(), 0);
        foreach (var key in keys)
        {
            if (await client.GetIssueAsync(key, Fields, ct) is not { } raw)
            {
                missing++;
                tally.Report(key, "TASKS_JIRA_ISSUE_NOT_FOUND: Jira answered 404 (no such issue, or the service account cannot browse it)");
                continue;
            }
            List<JiraConnectionRow> targets = target is not null ? [target] : await TargetsAsync(globalId, raw, ct);
            if (targets.Count == 0)
                tally.Fail(key, $"TASKS_JIRA_PROJECT_UNBOUND: no Copilot project is bound to Jira project {ProjectKeyOf(raw)} through this connection");
            foreach (var connection in targets) await runner.ApplyAsync(client, connection, raw, true, tally, ct);
        }
        return new JiraKeyPullResult(keys.Count, tally.Created, tally.Updated, tally.Unchanged, tally.Failed, missing, tally.Error());
    }

    private async Task<List<JiraConnectionRow>> TargetsAsync(Guid globalId, JsonElement raw, CancellationToken ct)
    {
        var routes = await tx.ReadAsync(db => db.GlobalWebhookTargetsAsync(globalId, ProjectKeyOf(raw), ct));
        List<JiraConnectionRow> all = [with(capacity: routes.Count)];
        foreach (var r in routes)
            if (await tx.ReadAsync(db => db.GetConnectionAsync(r.WorkspaceId, r.Id, ct)) is { } c) all.Add(c);
        return all;
    }

    private static string ProjectKeyOf(JsonElement raw) =>
        JiraIssueParser.Obj(raw, "fields") is { } f && JiraIssueParser.Obj(f, "project") is { } p ? JiraIssueParser.Text(p, "key") ?? "" : "";

    [GeneratedRegex(@"[\s,;]+")]
    private static partial Regex Separator();

    [GeneratedRegex("^[A-Z][A-Z0-9_]{0,19}-[0-9]{1,10}$")]
    private static partial Regex IssueKey();
}
