using System.Text;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Conflicts;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Jira.Webhooks;
using Copilot.Modules.Tasks.Persistence;
using Npgsql;
using static Copilot.Scenarios.TasksJiraScenarios;

namespace Copilot.Scenarios;

public static class TasksJiraSyncScenarios
{
    public const string Secret = "scenario-webhook-secret-0123456789";

    public static IEnumerable<Scenario> All(RunsFixture f, JiraScenarioState s)
    {
        yield return new("tasks_jira_sync_copilot_task_creates_issue", () => CreatesIssue(f, s));
        yield return new("tasks_jira_sync_copilot_edit_pushed_without_loop", () => Pushed(f, s));
        yield return new("tasks_jira_sync_jira_edit_pulled", () => Pulled(f, s));
        yield return new("tasks_jira_sync_conflicts_follow_policy", () => Conflicts(f, s));
        yield return new("tasks_jira_sync_webhook_bad_signature_rejected", () => BadSignature(f, s));
        yield return new("tasks_jira_sync_deleted_issue_marked_not_deleted", () => Deleted(f, s));
        foreach (var fix in TasksJiraFixScenarios.All(f, s)) yield return fix;
    }

    private static async Task<string?> CreatesIssue(RunsFixture f, JiraScenarioState s)
    {
        await f.As(f.Gina, m => m.Send(Connection(f, s, s.Jira, s.Connection) with { ApiToken = null, WebhookSecret = Secret }).AsTask());
        await DrainAsync(f);
        var item = await ItemAsync(f, s, s.LocalItem);
        var remote = s.Jira.Issues.Values.SingleOrDefault(i => i.Summary == "Việc tạo ở Copilot");
        return Expect(remote is { Key: "JRA-4", Status: "To Do" }, $"remote issue: {remote?.Key} {remote?.Status}")
            ?? Expect(item.Key == "JRA-4", $"local key: {item.Key}")
            ?? Expect(await OutboxAsync(f) == 0, "outbox not drained");
    }

    private static async Task<string?> Pushed(RunsFixture f, JiraScenarioState s)
    {
        var item = await ByKeyAsync(f, s, "JRA-1");
        var writes = s.Jira.Writes.Count;
        await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(s.Workspace, item.Id, null,
            new TaskItemFields { Title = "Đăng nhập SSO v2", Status = "In Progress", StatusCategory = "in_progress" })).AsTask());
        await DrainAsync(f);
        var remote = s.Jira.Get("JRA-1");
        var events = await EventsAsync(f, s, item.Id);
        await WebhookAsync(f, s, remote.Id);
        await DrainAsync(f);
        var rerun = await RunAsync(f, s, s.Connection);
        var after = await EventsAsync(f, s, item.Id);
        var sent = s.Jira.Writes.Skip(writes).ToList();
        return Expect(remote is { Summary: "Đăng nhập SSO v2", Status: "To Do" }, $"remote: {remote.Summary} / {remote.Status}")
            ?? Expect(sent.Any(w => w.StartsWith("PUT", StringComparison.Ordinal)) && !sent.Any(w => w.Contains("/transitions", StringComparison.Ordinal)),
                $"writes: {string.Join(" | ", sent.Select(w => w[..Math.Min(60, w.Length)]))}")
            ?? Expect(after.Count == events.Count, $"echo changed the task: {string.Join(",", after.Take(after.Count - events.Count).Select(e => $"{e.Field}:{e.Source}"))}")
            ?? Expect(rerun is { Created: 0, Updated: 0 }, $"poll after push: c={rerun.Created} u={rerun.Updated}")
            ?? Expect(await OutboxAsync(f) == 0, "outbox not drained");
    }

    private static async Task<string?> Pulled(RunsFixture f, JiraScenarioState s)
    {
        var before = (await EventsAsync(f, s, (await ByKeyAsync(f, s, "JRA-2")).Id)).Select(e => e.Id).ToHashSet();
        s.Jira.Edit("JRA-2", i => { i.Summary = "Sửa ở Jira"; i.Priority = "High"; });
        await WebhookAsync(f, s, s.Jira.Get("JRA-2").Id);
        await DrainAsync(f);
        var item = await ByKeyAsync(f, s, "JRA-2");
        var latest = (await EventsAsync(f, s, item.Id)).Where(e => !before.Contains(e.Id)).ToList();
        return Expect(item is { Title: "Sửa ở Jira", Priority: "High" }, $"local: {item.Title} / {item.Priority}")
            ?? Expect(latest.All(e => e.Source == "jira") && latest.Select(e => e.Field).Order().SequenceEqual(["priority", "title"]),
                $"events: {string.Join(",", latest.Select(e => $"{e.Field}:{e.Source}"))}")
            ?? Expect(await OutboxAsync(f) == 0, "a Jira change was queued to go back to Jira");
    }

    private static async Task<string?> Conflicts(RunsFixture f, JiraScenarioState s)
    {
        var manual = await BothEditAsync(f, s, "JRA-3", "manual", new TaskItemFields { Title = "Copilot đổi" }, i => i.Summary = "Jira đổi");
        var listed = await f.As(f.Frank, m => m.Query(new ListJiraConflictsQuery(s.Workspace)).AsTask());
        var held = (await ByKeyAsync(f, s, "JRA-3")).Title == "Copilot đổi" && s.Jira.Get("JRA-3").Summary == "Jira đổi";
        await f.As(f.Frank, m => m.Send(new ResolveJiraConflictCommand(s.Workspace, manual, JiraField.Title, "copilot")).AsTask());
        await DrainAsync(f);
        var resolved = s.Jira.Get("JRA-3").Summary;
        var left = await f.As(f.Frank, m => m.Query(new ListJiraConflictsQuery(s.Workspace)).AsTask());
        var first = await BothEditAsync(f, s, "JRA-1", "manual", new TaskItemFields { Priority = new("Low") }, i => i.Priority = "Highest");
        await f.As(f.Frank, m => m.Send(new ResolveJiraConflictCommand(s.Workspace, first, JiraField.Priority, "jira")).AsTask());
        await DrainAsync(f);
        var jiraWins = ((await ByKeyAsync(f, s, "JRA-1")).Priority, s.Jira.Get("JRA-1").Priority);
        var second = await BothEditAsync(f, s, "JRA-2", "manual", new TaskItemFields { Priority = new("Low") }, i => i.Priority = "Lowest");
        await f.As(f.Frank, m => m.Send(new ResolveJiraConflictCommand(s.Workspace, second, JiraField.Priority, "copilot")).AsTask());
        await DrainAsync(f);
        var copilotWins = ((await ByKeyAsync(f, s, "JRA-2")).Priority, s.Jira.Get("JRA-2").Priority);
        await PolicyAsync(f, "manual");
        return Expect(listed.Any(c => c.ItemId == manual && c is { Field: "title", Local: "Copilot đổi", Remote: "Jira đổi" }),
                $"conflicts: {string.Join(",", listed.Select(c => $"{c.JiraKey}.{c.Field}"))}")
            ?? Expect(held, "manual conflict overwrote a side")
            ?? Expect(resolved == "Copilot đổi" && left.Count == 0, $"after resolve: remote '{resolved}', {left.Count} conflicts left")
            ?? Expect(jiraWins == ("Highest", "Highest"), $"jira_wins: {jiraWins}")
            ?? Expect(copilotWins == ("Low", "Low"), $"copilot_wins: {copilotWins}");
    }

    private static async Task<string?> BadSignature(RunsFixture f, JiraScenarioState s)
    {
        var body = Body("jira:issue_updated", s.Jira.Get("JRA-1").Id);
        var wrong = await Throws<UnauthenticatedException>(() => f.Anonymous(m => m.Send(new ReceiveJiraWebhookCommand(s.Connection, body,
            JiraSignature.Sign("not-the-secret-0123456789", body))).AsTask()));
        var missing = await Throws<UnauthenticatedException>(() => f.Anonymous(m => m.Send(new ReceiveJiraWebhookCommand(s.Connection, body, null)).AsTask()));
        var unknown = await Throws<UnauthenticatedException>(() => f.Anonymous(m => m.Send(new ReceiveJiraWebhookCommand(Guid.CreateVersion7(), body,
            JiraSignature.Sign(Secret, body))).AsTask()));
        return Expect(wrong?.Reason == "TASKS_JIRA_WEBHOOK_SIGNATURE", $"wrong signature: {wrong?.Reason ?? "accepted"}")
            ?? Expect(missing is not null && unknown is not null, "missing signature or unknown connection accepted")
            ?? Expect(await CountAsync(f, "SELECT count(*) FROM tasks_jira.inbox") == 0, "a rejected webhook was queued");
    }

    private static async Task<string?> Deleted(RunsFixture f, JiraScenarioState s)
    {
        var remote = s.Jira.Get("JRA-3");
        s.Jira.Issues.TryRemove(remote.Id, out _);
        await WebhookAsync(f, s, remote.Id, "jira:issue_deleted");
        await DrainAsync(f);
        var item = await ByKeyAsync(f, s, "JRA-3");
        return Expect(item.DeletedRemoteAt is not null, "deleted_remote_at not set")
            ?? Expect(await CountAsync(f, "SELECT count(*) FROM tasks.items WHERE key = 'JRA-3'") == 1, "the task was deleted");
    }

    private static async Task<Guid> BothEditAsync(RunsFixture f, JiraScenarioState s, string key, string policy, TaskItemFields local, Action<FakeJira.Issue> remote)
    {
        await PolicyAsync(f, policy);
        var item = await ByKeyAsync(f, s, key);
        await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(s.Workspace, item.Id, null, local)).AsTask());
        s.Jira.Edit(key, remote);
        await WebhookAsync(f, s, s.Jira.Get(key).Id);
        await DrainAsync(f);
        return item.Id;
    }

    public static Task PolicyAsync(RunsFixture f, string conflict) => Task.CompletedTask;

    public static async Task DrainAsync(RunsFixture f)
    {
        var (inbox, pusher) = (f.Get<JiraInbox>(), f.Get<JiraPusher>());
        for (var i = 0; i < 20; i++)
            if (!await inbox.DrainOnceAsync(CancellationToken.None) & !await pusher.PushOnceAsync(CancellationToken.None)) return;
    }

    public static async Task WebhookAsync(RunsFixture f, JiraScenarioState s, string issueId, string name = "jira:issue_updated")
    {
        var body = Body(name, issueId);
        await f.Anonymous(m => m.Send(new ReceiveJiraWebhookCommand(s.Connection, body, JiraSignature.Sign(Secret, body))).AsTask());
    }

    private static byte[] Body(string name, string issueId) =>
        Encoding.UTF8.GetBytes($$$"""{"timestamp":1,"webhookEvent":"{{{name}}}","issue":{"id":"{{{issueId}}}","key":"x"}}""");

    public static async Task<ItemRow> ItemAsync(RunsFixture f, JiraScenarioState s, Guid id) => await f.As(f.Frank, m => m.Query(new GetTaskItemQuery(s.Workspace, id)).AsTask());

    public static async Task<ItemRow> ByKeyAsync(RunsFixture f, JiraScenarioState s, string key) => (await ItemsAsync(f, s, s.Project)).Single(i => i.Key == key);

    private static async Task<List<ItemEventRow>> EventsAsync(RunsFixture f, JiraScenarioState s, Guid id) =>
        await f.As(f.Frank, m => m.Query(new ListTaskItemEventsQuery(s.Workspace, id, 500)).AsTask());

    public static Task<long> OutboxAsync(RunsFixture f) => CountAsync(f, "SELECT count(*) FROM tasks_jira.outbox");

    public static async Task<long> CountAsync(RunsFixture f, string sql)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }
}
