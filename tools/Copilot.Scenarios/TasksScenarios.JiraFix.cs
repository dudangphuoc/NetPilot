using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Conflicts;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Global;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Journal;
using Npgsql;
using static Copilot.Scenarios.TasksJiraScenarios;
using static Copilot.Scenarios.TasksJiraSyncScenarios;

namespace Copilot.Scenarios;

public static class TasksJiraFixScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f, JiraScenarioState s)
    {
        yield return new("tasks_jira_fix_failed_create_retries_without_duplicate", () => CreateRetry(f, s));
        yield return new("tasks_jira_fix_import_events_keep_jira_times", () => History(f, s));
        yield return new("tasks_jira_fix_key_clash_imports_with_new_key", () => KeyClash(f, s));
        yield return new("tasks_jira_fix_bad_settings_and_site_change", () => Guards(f, s));
        yield return new("tasks_jira_fix_comments_and_worklogs_both_ways", () => Journal(f, s));
        yield return new("tasks_jira_fix_site_change_refused_with_links", () => SiteChange(f, s));
        yield return new("tasks_jira_fix_journal_refusals_do_not_block_outbox", () => Refusals(f, s));
        yield return new("tasks_jira_fix_conflicts_filtered_by_item", () => ConflictFilter(f, s));
        foreach (var review in TasksJiraReviewScenarios.All(f, s)) yield return review;
    }

    private static async Task<string?> SiteChange(RunsFixture f, JiraScenarioState s)
    {
        var linked = await Throws<ConflictException>(() => JiraConnect.SaveAsync(f, f.Gina, Connection(f, s, s.Jira, s.Connection) with
            { BaseUrl = "https://other.atlassian.net" }));
        var spare = await f.As(f.Gina, m => m.Send(new SaveGlobalJiraConnectionCommand(null, "Scenario Jira trống " + s.Project.ToString("N")[^8..], s.Jira.BaseUrl,
            s.Jira.Email, s.Jira.Token, JiraConnect.DefaultWebhookSecret)).AsTask(), instanceAdmin: true);
        await f.As(f.Gina, m => m.Send(new SaveGlobalJiraConnectionCommand(spare, "Scenario Jira trống " + s.Project.ToString("N")[^8..],
            "https://other.atlassian.net", s.Jira.Email, s.Jira.Token, null)).AsTask(), instanceAdmin: true);
        var listed = await f.As(f.Frank, m => m.Query(new ListJiraConnectionsQuery(s.Workspace)).AsTask());
        var globals = await f.As(f.Gina, m => m.Query(new ListGlobalJiraConnectionsQuery()).AsTask(), instanceAdmin: true);
        await f.As(f.Gina, m => m.Send(new DeleteGlobalJiraConnectionCommand(spare)).AsTask(), instanceAdmin: true);
        return Expect(linked?.Reason == "TASKS_JIRA_SITE_CHANGE_HAS_LINKS", $"site change with links: {linked?.Reason ?? "accepted"}")
            ?? Expect(listed.Single(c => c.Id == s.Connection).BaseUrl == s.Jira.BaseUrl, "linked connection moved to another site")
            ?? Expect(globals.Single(c => c.Id == spare).BaseUrl == "https://other.atlassian.net", "a connection without links could not change site");
    }

    private static async Task<string?> Refusals(RunsFixture f, JiraScenarioState s)
    {
        var item = await ByKeyAsync(f, s, "JRA-1");
        var before = s.Jira.Get("JRA-1").Comments.Count;
        s.Jira.TimeTracking = false;
        await f.As(f.Frank, m => m.Send(new AddTaskCommentCommand(s.Workspace, item.Id, new string('x', 40_000))).AsTask());
        await f.As(f.Frank, m => m.Send(new AddTaskWorklogCommand(s.Workspace, item.Id, 600, new DateTimeOffset(2026, 11, 21, 9, 0, 0, TimeSpan.Zero), "")).AsTask());
        await f.As(f.Frank, m => m.Send(new AddTaskCommentCommand(s.Workspace, item.Id, "Sau worklog bị từ chối")).AsTask());
        await DrainAsync(f);
        s.Jira.TimeTracking = true;
        var remote = s.Jira.Get("JRA-1").Comments.Skip(before).Select(c => FakeJira.Text(c["body"])).ToList();
        var skipped = await TextAsync(f, $"SELECT push_error FROM tasks.item_worklogs WHERE item_id = '{item.Id}' AND seconds = 600");
        var pending = await CountAsync(f, $"SELECT count(*) FROM tasks.item_comments WHERE item_id = '{item.Id}' AND source = 'copilot' AND external_id IS NULL");
        return Expect(remote.Count == 2 && remote[0].EndsWith('…') && remote[1].Contains("Sau worklog", StringComparison.Ordinal),
                $"Jira got {remote.Count} new comments")
            ?? Expect(remote[0].Length <= JiraJournalPush.MaxComment, $"long comment sent with {remote[0].Length} characters")
            ?? Expect(skipped?.StartsWith("jira 400", StringComparison.Ordinal) == true, $"refused worklog: {skipped ?? "not marked"}")
            ?? Expect(pending == 0, $"{pending} comments still pending")
            ?? Expect(await OutboxAsync(f) == 0, "a refused worklog kept the outbox busy");
    }

    private static async Task<string?> ConflictFilter(RunsFixture f, JiraScenarioState s)
    {
        await PolicyAsync(f, "manual");
        List<Guid> items = [];
        foreach (var key in new[] { "JRA-1", "JRA-2" })
        {
            var item = await ByKeyAsync(f, s, key);
            await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(s.Workspace, item.Id, null, new TaskItemFields { Title = "Copilot lọc " + key })).AsTask());
            s.Jira.Edit(key, i => i.Summary = "Jira lọc " + key);
            await WebhookAsync(f, s, s.Jira.Get(key).Id);
            await DrainAsync(f);
            items.Add(item.Id);
        }
        var all = await f.As(f.Frank, m => m.Query(new ListJiraConflictsQuery(s.Workspace)).AsTask());
        var one = await f.As(f.Frank, m => m.Query(new ListJiraConflictsQuery(s.Workspace, items[1])).AsTask());
        foreach (var id in items) await f.As(f.Frank, m => m.Send(new ResolveJiraConflictCommand(s.Workspace, id, "title", "jira")).AsTask());
        await DrainAsync(f);
        return Expect(items.All(id => all.Any(c => c.ItemId == id)), $"workspace conflicts: {all.Count}")
            ?? Expect(one is [{ Field: "title" }] && one[0].ItemId == items[1], $"item conflicts: {string.Join(",", one.Select(c => $"{c.JiraKey}.{c.Field}"))}");
    }

    private static async Task<string?> CreateRetry(RunsFixture f, JiraScenarioState s)
    {
        const string title = "Việc bị chặn ở Copilot";
        s.Jira.AfterCreate = i => i.BrokenCreated = "not-a-time";
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(s.Workspace, title, "", s.Project, "Blocked", "todo", null, null, null, null, null,
            [])).AsTask());
        await DrainAsync(f);
        var error = await TextAsync(f, $"SELECT last_error FROM tasks_jira.outbox WHERE item_id = '{item.Id}'");
        foreach (var broken in s.Jira.Issues.Values.Where(i => i.Summary == title)) broken.BrokenCreated = null;
        await ExecAsync(f, "UPDATE tasks_jira.outbox SET next_at = now() - interval '1 minute'");
        await DrainAsync(f);
        var copies = s.Jira.Issues.Values.Count(i => i.Summary == title);
        await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(s.Workspace, item.Id, null,
            new TaskItemFields { Status = "In Progress", StatusCategory = "in_progress" })).AsTask());
        await DrainAsync(f);
        var remote = s.Jira.Issues.Values.Single(i => i.Summary == title);
        var local = await ItemAsync(f, s, item.Id);
        return Expect(error?.Contains("TASKS_JIRA_PAYLOAD", StringComparison.Ordinal) == true, $"first push error: {error}")
            ?? Expect(copies == 1, $"{copies} Jira issues after a retry")
            ?? Expect(remote.Status == "To Do" && local.Status == "In Progress", $"remote status: {remote.Status}, board status: {local.Status}")
            ?? Expect(local.Key == remote.Key, $"local key {local.Key}, Jira key {remote.Key}")
            ?? Expect(await OutboxAsync(f) == 0, "outbox not drained");
    }

    private static async Task<string?> History(RunsFixture f, JiraScenarioState s)
    {
        var issue = s.Jira.Add("JRA", "Lịch sử trạng thái");
        foreach (var to in new[] { "In Progress", "Done", "Review" }) s.Jira.Move(issue.Key, to);
        var run = await RunAsync(f, s, s.Connection);
        var item = await ByKeyAsync(f, s, issue.Key);
        var events = (await EventsAsync(f, s, item.Id)).OrderBy(e => e.At).ThenBy(e => e.Id).ToList();
        var status = events.Where(e => e.Field is "status" or "status_category").Select(e => $"{e.Field}={e.New?.Trim('"')}@{e.At:HH:mm}").ToList();
        var jira = await TextAsync(f, $"SELECT jira_status || '/' || jira_status_category FROM tasks_jira.links WHERE item_id = '{item.Id}'");
        var created = $"{issue.Created:HH:mm}";
        return Expect(run.Status == "succeeded" && run.Created == 1, $"run: {run.Status} c={run.Created} {run.Error}")
            ?? Expect(item is { Status: "To Do", StatusCategory: "todo" }, $"board: {item.Status}/{item.StatusCategory}")
            ?? Expect(status.Order(StringComparer.Ordinal).SequenceEqual([$"status=To Do@{created}", $"status_category=todo@{created}"]), $"status events: {string.Join(", ", status)}")
            ?? Expect(events.All(e => e.At == issue.Created), "import events do not carry the Jira creation time")
            ?? Expect(jira == "Review/todo", $"Jira status on the link: {jira}");
    }

    private static async Task<string?> KeyClash(RunsFixture f, JiraScenarioState s)
    {
        var mine = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(s.Workspace, "Việc riêng ở Copilot", "", null, null, null, null, null, null, null,
            null, [])).AsTask());
        var prefix = mine.Key[..mine.Key.LastIndexOf('-')];
        var broken = s.Jira.Add(prefix, "Ngày tạo hỏng", i => { i.Key = prefix + "-900"; i.BrokenCreated = "not-a-time"; });
        var clash = s.Jira.Add(prefix, "Issue trùng key", i => i.Key = mine.Key);
        var run = await RunAsync(f, s, s.Connection);
        s.Jira.Issues.TryRemove(broken.Id, out _);
        var cursor = (await f.As(f.Frank, m => m.Query(new ListJiraConnectionsQuery(s.Workspace)).AsTask())).Single(c => c.Id == s.Connection).Cursor;
        var imported = (await ItemsAsync(f, s, s.Project)).SingleOrDefault(i => i.Title == "Issue trùng key");
        var kept = await ItemAsync(f, s, mine.Id);
        var linked = imported is null ? null : await TextAsync(f, $"SELECT jira_key FROM tasks_jira.links WHERE item_id = '{imported.Id}'");
        return Expect(run is { Status: "partial", Failed: 1 }, $"run: {run.Status} failed={run.Failed} {run.Error}")
            ?? Expect(imported is not null && imported.Key != mine.Key, $"clashing issue imported as {imported?.Key}")
            ?? Expect(linked == mine.Key, $"link keeps the Jira key: {linked}")
            ?? Expect(kept is { Title: "Việc riêng ở Copilot" } && kept.Key == mine.Key, $"local task changed: {kept.Key} {kept.Title}")
            ?? Expect(cursor == clash.Updated, $"cursor {cursor:O} stopped before {clash.Updated:O}");
    }

    private static async Task<string?> Guards(RunsFixture f, JiraScenarioState s)
    {
        await WebhookAsync(f, s, s.Jira.Get("JRA-1").Id);
        await DrainAsync(f);
        var stuck = await CountAsync(f, "SELECT count(*) FROM tasks_jira.inbox");
        await PolicyAsync(f, "manual");
        var moved = await Throws<ValidationException>(() => JiraConnect.SaveAsync(f, f.Gina, Connection(f, s, s.Jira, s.Connection) with
            { ApiToken = null, BaseUrl = "https://other.atlassian.net" }));
        var stored = (await f.As(f.Frank, m => m.Query(new ListJiraConnectionsQuery(s.Workspace)).AsTask())).Single(c => c.Id == s.Connection).BaseUrl;
        return Expect(stuck == 0, "a numeric conflict setting broke the webhook worker")
            ?? Expect(moved?.Metadata.ContainsKey("api_token") == true, "site changed while keeping the old token")
            ?? Expect(stored == s.Jira.BaseUrl, $"site changed to {stored}");
    }

    private static async Task<string?> Journal(RunsFixture f, JiraScenarioState s)
    {
        var item = await ByKeyAsync(f, s, "JRA-2");
        foreach (var text in new[] { "Bình luận một", "Bình luận hai", "Bình luận ba" }) s.Jira.Comment("JRA-2", "acc-ann", text);
        s.Jira.Worklog("JRA-2", "acc-ann", 1800);
        await WebhookAsync(f, s, s.Jira.Get("JRA-2").Id);
        await DrainAsync(f);
        var pulled = await f.As(f.Frank, m => m.Query(new ListTaskCommentsQuery(s.Workspace, item.Id, 0)).AsTask());
        var pulledLogs = await f.As(f.Frank, m => m.Query(new ListTaskWorklogsQuery(s.Workspace, item.Id, 0)).AsTask());
        await f.As(f.Frank, m => m.Send(new AddTaskCommentCommand(s.Workspace, item.Id, "Bình luận từ Copilot")).AsTask());
        await f.As(f.Frank, m => m.Send(new AddTaskWorklogCommand(s.Workspace, item.Id, 3600, new DateTimeOffset(2026, 11, 20, 9, 0, 0, TimeSpan.Zero), "")).AsTask());
        await DrainAsync(f);
        await WebhookAsync(f, s, s.Jira.Get("JRA-2").Id);
        await DrainAsync(f);
        var rerun = await RunAsync(f, s, s.Connection);
        var remote = s.Jira.Get("JRA-2");
        var comments = await f.As(f.Frank, m => m.Query(new ListTaskCommentsQuery(s.Workspace, item.Id, 0)).AsTask());
        var logs = await f.As(f.Frank, m => m.Query(new ListTaskWorklogsQuery(s.Workspace, item.Id, 0)).AsTask());
        return Expect(pulled.Count == 3 && pulled.All(c => c.Source == "jira") && pulled[0] is { Body: "Bình luận một", AuthorName: "Person acc-ann" },
                $"pulled comments: {string.Join(" | ", pulled.Select(c => $"{c.Source}:{c.Body}:{c.AuthorName}"))}")
            ?? Expect(pulledLogs is [{ Seconds: 1800, Source: "jira" }], $"pulled worklogs: {pulledLogs.Count}")
            ?? Expect(remote.Comments.Count == 4 && remote.Comments[3].ToJsonString().Contains("Copilot\"", StringComparison.Ordinal),
                $"Jira comments: {remote.Comments.Count}")
            ?? Expect(remote.Worklogs.Count == 2 && remote.Worklogs[1]["timeSpentSeconds"]?.GetValue<int>() == 3600, $"Jira worklogs: {remote.Worklogs.Count}")
            ?? Expect(comments.Count == 4 && logs.Count == 2, $"after echo: {comments.Count} comments, {logs.Count} worklogs")
            ?? Expect(comments.Single(c => c.Source == "copilot").ExternalId?.StartsWith("jira:", StringComparison.Ordinal) == true, "pushed comment not marked")
            ?? Expect(rerun.Status == "succeeded" && rerun.Created == 0, $"poll after journal push: {rerun.Status} c={rerun.Created} {rerun.Error}");
    }

    private static async Task<List<Copilot.Modules.Tasks.Persistence.ItemEventRow>> EventsAsync(RunsFixture f, JiraScenarioState s, Guid id) =>
        await f.As(f.Frank, m => m.Query(new ListTaskItemEventsQuery(s.Workspace, id, 500)).AsTask());

    private static async Task<string?> TextAsync(RunsFixture f, string sql)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        return await cmd.ExecuteScalarAsync() as string;
    }

    private static async Task ExecAsync(RunsFixture f, string sql)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }
}
