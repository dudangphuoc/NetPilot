using System.Text;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Webhooks;
using Copilot.Modules.Tasks.Journal;
using Npgsql;
using static Copilot.Scenarios.TasksJiraScenarios;
using static Copilot.Scenarios.TasksJiraSyncScenarios;

namespace Copilot.Scenarios;

public static class TasksJiraReviewScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f, JiraScenarioState s)
    {
        yield return new("tasks_jira_review_stale_webhook_not_read", () => StaleWebhook(f, s));
        yield return new("tasks_jira_review_estimate_rounds_up_and_create_baseline", () => CreateBaseline(f, s));
        yield return new("tasks_jira_review_import_reads_no_changelog", () => NoChangelog(f, s));
        yield return new("tasks_jira_review_update_retries_rename", () => RenameRetry(f, s));
        yield return new("tasks_jira_review_worklog_note_both_ways", () => WorklogNote(f, s));
        yield return new("tasks_jira_review_push_error_listed", () => PushError(f, s));
        yield return new("tasks_jira_review_edit_during_push_not_lost", () => EditDuringPush(f, s));
    }

    private static async Task<string?> StaleWebhook(RunsFixture f, JiraScenarioState s)
    {
        var issue = s.Jira.Get("JRA-1");
        await SignedAsync(f, s, issue.Id, issue.Updated);
        await DrainAsync(f);
        var mark = await StampAsync(f, $"SELECT jira_updated FROM tasks_jira.links WHERE jira_id = '{issue.Id}'");
        var before = Reads(s, issue.Id);
        await SignedAsync(f, s, issue.Id, mark);
        await DrainAsync(f);
        var stale = Reads(s, issue.Id) - before;
        s.Jira.Edit("JRA-1", i => i.Summary = "Tiêu đề mới qua webhook");
        await SignedAsync(f, s, issue.Id, s.Jira.Get("JRA-1").Updated);
        await DrainAsync(f);
        var fresh = Reads(s, issue.Id) - before - stale;
        var item = await ByKeyAsync(f, s, "JRA-1");
        return Expect(stale == 0, $"stale webhook read the issue {stale} times")
            ?? Expect(fresh >= 1, "newer webhook did not read the issue")
            ?? Expect(item.Title == "Tiêu đề mới qua webhook", $"title not pulled: {item.Title}")
            ?? Expect(await CountAsync(f, "SELECT count(*) FROM tasks_jira.inbox") == 0, "inbox not drained");
    }

    private static async Task<string?> CreateBaseline(RunsFixture f, JiraScenarioState s)
    {
        const string title = "Ước lượng lẻ giây";
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(s.Workspace, title, "", s.Project, null, null, null, null, null, 90, null,
            ["needs review"])).AsTask());
        await DrainAsync(f);
        var remote = s.Jira.Issues.Values.Single(i => i.Summary == title);
        var local = await ItemAsync(f, s, item.Id);
        var conflict = await CountAsync(f, $"SELECT count(*) FROM tasks_jira.links WHERE item_id = '{item.Id}' AND conflict IS NOT NULL");
        return Expect(remote.Estimate == 120, $"Jira estimate: {remote.Estimate}")
            ?? Expect(remote.Labels is ["needs_review"], $"Jira labels: {string.Join(",", remote.Labels)}")
            ?? Expect(local.EstimateSeconds == 120 && local.Labels is ["needs_review"], $"local: {local.EstimateSeconds} {string.Join(",", local.Labels)}")
            ?? Expect(conflict == 0, "create left a conflict")
            ?? Expect(await OutboxAsync(f) == 0, "outbox not drained");
    }

    private static async Task<string?> NoChangelog(RunsFixture f, JiraScenarioState s)
    {
        var issue = s.Jira.Add("JRA", "Trạng thái đã xoá khỏi quy trình");
        foreach (var to in new[] { "In Progress", "Done", "Old Verified", "Done" }) s.Jira.Move(issue.Key, to);
        var reads = ChangelogReads(s);
        var run = await RunAsync(f, s, s.Connection);
        var item = await ByKeyAsync(f, s, issue.Key);
        var events = await f.As(f.Frank, m => m.Query(new ListTaskItemEventsQuery(s.Workspace, item.Id, 500)).AsTask());
        var categories = events.Where(e => e.Field == "status_category").Select(e => e.New?.Trim('"')).ToList();
        return Expect(run.Status == "succeeded", $"run: {run.Status} {run.Error}")
            ?? Expect(ChangelogReads(s) == reads, $"import read the changelog or the status list {ChangelogReads(s) - reads} times")
            ?? Expect(categories.SequenceEqual(["done"]) && item.Status == "Done", $"board: {item.Status}, category events: {string.Join(", ", categories)}");
    }

    private static int ChangelogReads(JiraScenarioState s) =>
        s.Jira.Requests.Count(r => r.Contains("/changelog", StringComparison.Ordinal) || r.Contains("/rest/api/3/status", StringComparison.Ordinal));

    private static async Task<string?> RenameRetry(RunsFixture f, JiraScenarioState s)
    {
        const string title = "Đổi key bị lỡ";
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(s.Workspace, title, "", s.Project, null, null, null, null, null, null, null,
            [])).AsTask());
        await DrainAsync(f);
        var remote = s.Jira.Issues.Values.Single(i => i.Summary == title);
        await ExecAsync(f, $"UPDATE tasks.items SET key = 'TMP-9001' WHERE id = '{item.Id}'");
        await ExecAsync(f, $"UPDATE tasks_jira.links SET jira_updated = 'epoch' WHERE item_id = '{item.Id}'");
        await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(s.Workspace, item.Id, null, new TaskItemFields { Title = title + " (sửa)" })).AsTask());
        await DrainAsync(f);
        var local = await ItemAsync(f, s, item.Id);
        return Expect(local.Key == remote.Key, $"local key {local.Key}, Jira key {remote.Key}")
            ?? Expect(s.Jira.Get(remote.Key).Summary == title + " (sửa)", "edit not pushed")
            ?? Expect(await OutboxAsync(f) == 0, "outbox not drained");
    }

    private static async Task<string?> WorklogNote(RunsFixture f, JiraScenarioState s)
    {
        var item = await ByKeyAsync(f, s, "JRA-2");
        await f.As(f.Frank, m => m.Send(new AddTaskWorklogCommand(s.Workspace, item.Id, 1200, new DateTimeOffset(2026, 11, 22, 9, 0, 0, TimeSpan.Zero),
            "Sửa lỗi đăng nhập")).AsTask());
        await DrainAsync(f);
        var pushed = s.Jira.Get("JRA-2").Worklogs.LastOrDefault(w => w["timeSpentSeconds"]?.GetValue<int>() == 1200);
        s.Jira.Worklog("JRA-2", "acc-ann", 900, "Ghi chú từ Jira");
        await WebhookAsync(f, s, s.Jira.Get("JRA-2").Id);
        await DrainAsync(f);
        var logs = await f.As(f.Frank, m => m.Query(new ListTaskWorklogsQuery(s.Workspace, item.Id, 0)).AsTask());
        var pulled = logs.SingleOrDefault(w => w.Seconds == 900 && w.Source == "jira");
        return Expect(FakeJira.Text(pushed?["comment"]) == "Sửa lỗi đăng nhập", $"Jira worklog comment: {pushed?["comment"]?.ToJsonString() ?? "none"}")
            ?? Expect(pulled?.Note == "Ghi chú từ Jira", $"pulled note: {pulled?.Note ?? "no worklog"}")
            ?? Expect(logs.Count(w => w.Seconds == 1200) == 1, "pushed worklog imported back");
    }

    private static async Task<string?> PushError(RunsFixture f, JiraScenarioState s)
    {
        var item = await ByKeyAsync(f, s, "JRA-2");
        s.Jira.TimeTracking = false;
        await f.As(f.Frank, m => m.Send(new AddTaskWorklogCommand(s.Workspace, item.Id, 660, new DateTimeOffset(2026, 11, 23, 9, 0, 0, TimeSpan.Zero), ""))
            .AsTask());
        await DrainAsync(f);
        s.Jira.TimeTracking = true;
        var logs = await f.As(f.Frank, m => m.Query(new ListTaskWorklogsQuery(s.Workspace, item.Id, 0)).AsTask());
        var refused = logs.Single(w => w.Seconds == 660);
        var comments = await f.As(f.Frank, m => m.Query(new ListTaskCommentsQuery(s.Workspace, item.Id, 0)).AsTask());
        return Expect(refused.PushError == "jira 400: Time Tracking is disabled.", $"push_error: {refused.PushError ?? "none"}")
            ?? Expect(refused.ExternalId is null, $"refused worklog marked pushed: {refused.ExternalId}")
            ?? Expect(comments.All(c => c.PushError is null), "a pushed comment carries a push error");
    }

    private static async Task<string?> EditDuringPush(RunsFixture f, JiraScenarioState s)
    {
        const string title = "Jira sửa trong lúc đẩy";
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(s.Workspace, title, "", s.Project, null, null, null, null, null, null, null,
            ["base"])).AsTask());
        await DrainAsync(f);
        s.Jira.AfterUpdate = i => i.Labels = ["base", "tu_jira"];
        await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(s.Workspace, item.Id, null, new TaskItemFields { Title = title + " (sửa)" })).AsTask());
        await DrainAsync(f);
        var remote = s.Jira.Issues.Values.Single(i => i.Summary.StartsWith(title, StringComparison.Ordinal));
        var mark = await StampAsync(f, $"SELECT jira_updated FROM tasks_jira.links WHERE item_id = '{item.Id}'");
        await SignedAsync(f, s, remote.Id, remote.Updated);
        await DrainAsync(f);
        var local = await ItemAsync(f, s, item.Id);
        return Expect(remote.Summary == title + " (sửa)" && remote.Labels is ["base", "tu_jira"], $"Jira: {remote.Summary} {string.Join(",", remote.Labels)}")
            ?? Expect(mark < remote.Updated, $"link marked {mark:O} although Jira changed labels at {remote.Updated:O}")
            ?? Expect(local.Labels.Contains("tu_jira"), $"label edited on Jira during the push never came back: {string.Join(",", local.Labels)}");
    }

    private static async Task SignedAsync(RunsFixture f, JiraScenarioState s, string issueId, DateTimeOffset updated)
    {
        var stamp = FakeJira.Issue.Stamp(updated);
        var body = Encoding.UTF8.GetBytes($$$$"""{"webhookEvent":"jira:issue_updated","issue":{"id":"{{{{issueId}}}}","fields":{"updated":"{{{{stamp}}}}"}}}""");
        await f.Anonymous(m => m.Send(new ReceiveJiraWebhookCommand(s.Connection, body, JiraSignature.Sign(Secret, body))).AsTask());
    }

    private static int Reads(JiraScenarioState s, string issueId) =>
        s.Jira.Requests.Count(r => r.StartsWith($"GET /rest/api/3/issue/{issueId}?", StringComparison.Ordinal));

    private static async Task<DateTimeOffset> StampAsync(RunsFixture f, string sql)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        return new DateTimeOffset(DateTime.SpecifyKind((DateTime)(await cmd.ExecuteScalarAsync())!, DateTimeKind.Utc));
    }

    private static async Task ExecAsync(RunsFixture f, string sql)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }
}
