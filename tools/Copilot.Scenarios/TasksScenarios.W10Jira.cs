using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Status;
using Copilot.Modules.Tasks.Policies;
using Npgsql;
using static Copilot.Scenarios.TasksJiraScenarios;
using static Copilot.Scenarios.TasksJiraSyncScenarios;

namespace Copilot.Scenarios;

public static class TasksW10JiraScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f, JiraScenarioState s)
    {
        yield return new("tasks_w10_jira_status_change_keeps_board", () => JiraMoveKeepsBoard(f, s));
        yield return new("tasks_w10_jira_board_change_sends_nothing", () => BoardMoveSendsNothing(f, s));
        yield return new("tasks_w10_jira_push_transition", () => PushTransition(f, s));
        yield return new("tasks_w10_jira_push_refused_reported", () => PushRefused(f, s));
        yield return new("tasks_w10_jira_import_and_pull_admin_only", () => AdminOnly(f, s));
        yield return new("tasks_w10_jira_import_now_with_jql", () => ImportNow(f, s));
        yield return new("tasks_w10_jira_pull_updates_jira_status", () => Pull(f, s));
        yield return new("tasks_w10_jira_other_workspace_blind", () => OtherWorkspace(f, s));
    }

    private static async Task<string?> JiraMoveKeepsBoard(RunsFixture f, JiraScenarioState s)
    {
        var before = await ByKeyAsync(f, s, "JRA-2");
        s.Jira.Move("JRA-2", "Done");
        var remote = s.Jira.Get("JRA-2");
        await WebhookAsync(f, s, remote.Id);
        await DrainAsync(f);
        var after = await ByKeyAsync(f, s, "JRA-2");
        var link = await LinkAsync(f, f.Workspace, after.Id);
        return Expect(after.Status == before.Status && after.StatusCategory == before.StatusCategory && after.Version == before.Version,
                $"board moved: {before.Status}/{before.StatusCategory} v{before.Version} -> {after.Status}/{after.StatusCategory} v{after.Version}")
            ?? Expect(link is { JiraStatus: "Done", JiraStatusCategory: "done" } && link.JiraStatusAt == remote.Updated,
                $"Jira status on the link: {link?.JiraStatus}/{link?.JiraStatusCategory} at {link?.JiraStatusAt:O}, Jira updated {remote.Updated:O}");
    }

    private static async Task<string?> BoardMoveSendsNothing(RunsFixture f, JiraScenarioState s)
    {
        var item = await ByKeyAsync(f, s, "JRA-2");
        var (writes, requests) = (s.Jira.Writes.Count, s.Jira.Requests.Count);
        await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(f.Workspace, item.Id, null,
            new TaskItemFields { Status = "Review", StatusCategory = "in_progress" })).AsTask());
        await DrainAsync(f);
        var sent = s.Jira.Writes.Skip(writes).ToList();
        var link = await LinkAsync(f, f.Workspace, item.Id);
        return Expect(sent.Count == 0, $"board move wrote to Jira: {string.Join(" | ", sent.Select(w => w[..Math.Min(80, w.Length)]))}")
            ?? Expect(s.Jira.Requests.Count == requests, $"board move called Jira {s.Jira.Requests.Count - requests} times")
            ?? Expect(await OutboxAsync(f) == 0, "board move queued a push")
            ?? Expect(s.Jira.Get("JRA-2").Status == "Done" && link?.JiraStatus == "Done", $"Jira status: {s.Jira.Get("JRA-2").Status} / link {link?.JiraStatus}");
    }

    private static async Task<string?> PushTransition(RunsFixture f, JiraScenarioState s)
    {
        var item = await ByKeyAsync(f, s, "JRA-2");
        var remote = s.Jira.Get("JRA-2");
        var options = await f.As(f.Frank, m => m.Query(new ListJiraTransitionsQuery(f.Workspace, item.Id)).AsTask());
        var writes = s.Jira.Writes.Count;
        var link = await f.As(f.Frank, m => m.Send(new PushJiraStatusCommand(f.Workspace, item.Id, "21")).AsTask());
        var sent = s.Jira.Writes.Skip(writes).ToList();
        var after = await ItemAsync(f, item.Id);
        var timeline = await CountAsync(f, $"SELECT count(*) FROM tasks_history.entries WHERE item_id = '{item.Id}' AND kind = 'task.jira_transitioned'");
        return Expect(options.Select(o => o.ToStatus).Order().SequenceEqual(["In Progress", "To Do"]) && options.Single(o => o.Id == "21").ToCategory == "in_progress",
                $"transitions: {string.Join(", ", options.Select(o => $"{o.Id}:{o.Name}->{o.ToStatus}/{o.ToCategory}"))}")
            ?? Expect(sent is [var only] && only.StartsWith($"POST /rest/api/3/issue/{remote.Id}/transitions", StringComparison.Ordinal) && only.Contains("\"21\"", StringComparison.Ordinal),
                $"writes: {string.Join(" | ", sent)}")
            ?? Expect(remote.Status == "In Progress", $"Jira status: {remote.Status}")
            ?? Expect(link is { JiraStatus: "In Progress", JiraStatusCategory: "in_progress" }, $"link: {link.JiraStatus}/{link.JiraStatusCategory}")
            ?? Expect(after is { Status: "Review", StatusCategory: "in_progress" }, $"board: {after.Status}/{after.StatusCategory}")
            ?? Expect(timeline == 1, $"timeline entries: {timeline}");
    }

    private static async Task<string?> PushRefused(RunsFixture f, JiraScenarioState s)
    {
        var item = await ByKeyAsync(f, s, "JRA-2");
        s.Jira.RefuseTransition = "Resolution is required.";
        var refused = await Throws<PreconditionException>(() => f.As(f.Frank, m => m.Send(new PushJiraStatusCommand(f.Workspace, item.Id, "31")).AsTask()));
        s.Jira.RefuseTransition = null;
        var unknown = await Throws<PreconditionException>(() => f.As(f.Frank, m => m.Send(new PushJiraStatusCommand(f.Workspace, item.Id, "99")).AsTask()));
        var bad = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new PushJiraStatusCommand(f.Workspace, item.Id, "x; drop")).AsTask()));
        return Expect(refused?.Reason == "TASKS_JIRA_TRANSITION_REFUSED" && refused.Message.Contains("Resolution is required.", StringComparison.Ordinal),
                $"refused: {refused?.Reason} {refused?.Message}")
            ?? Expect(unknown?.Reason == "TASKS_JIRA_TRANSITION_UNAVAILABLE", $"unknown transition: {unknown?.Reason ?? "accepted"}")
            ?? Expect(bad?.Metadata.ContainsKey("transition_id") == true, "malformed transition id accepted")
            ?? Expect(s.Jira.Get("JRA-2").Status == "In Progress", $"Jira status after refusals: {s.Jira.Get("JRA-2").Status}");
    }

    private static async Task<string?> AdminOnly(RunsFixture f, JiraScenarioState s)
    {
        var item = await ByKeyAsync(f, s, "JRA-1");
        var import = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new ImportJiraIssuesCommand(f.Workspace, s.Connection, null)).AsTask()));
        var one = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new PullJiraStatusCommand(f.Workspace, item.Id, null)).AsTask()));
        var all = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new PullJiraStatusCommand(f.Workspace, null, null)).AsTask()));
        return Expect(import?.Reason == "IAM_PERMISSION_DENIED", $"member import: {import?.Reason ?? "allowed"}")
            ?? Expect(one?.Reason == "IAM_PERMISSION_DENIED" && all?.Reason == "IAM_PERMISSION_DENIED", $"member pull: {one?.Reason ?? "allowed"}, {all?.Reason ?? "allowed"}");
    }

    private static async Task<string?> ImportNow(RunsFixture f, JiraScenarioState s)
    {
        var added = s.Jira.Add("JRA", "Nhập ngay từ trang task", i => i.Status = "In Progress");
        var cursor = await CursorAsync(f, s);
        var run = await ImportAsync(f, s, "project = JRA AND labels is EMPTY");
        var again = await ImportAsync(f, s, null);
        var bad = await Throws<ValidationException>(() => f.As(f.Gina, m => m.Send(new ImportJiraIssuesCommand(f.Workspace, s.Connection, "project = JRA ORDER BY key")).AsTask()));
        var item = await ByKeyAsync(f, s, added.Key);
        var link = await LinkAsync(f, f.Workspace, item.Id);
        return Expect(run.Run is { Trigger: "manual", Status: "succeeded", Created: 1 }, $"import: {run.Run.Trigger} {run.Run.Status} c={run.Run.Created} {run.Run.Error}")
            ?? Expect(run.Search?.Contains("(project = JRA AND labels is EMPTY)", StringComparison.Ordinal) == true, $"search: {run.Search}")
            ?? Expect(again.Run is { Created: 0, Status: "succeeded" } && again.Search?.Contains("(project = JRA)", StringComparison.Ordinal) == true,
                $"default JQL: c={again.Run.Created} {again.Search}")
            ?? Expect(bad?.Metadata.ContainsKey("jql") == true, "JQL with ORDER BY accepted")
            ?? Expect(item is { Status: "In Progress", StatusCategory: "in_progress" } && link?.JiraStatus == "In Progress", $"imported: {item.Status} / {link?.JiraStatus}")
            ?? Expect(await CursorAsync(f, s) == cursor, "a manual import moved the poll cursor");
    }

    private static async Task<string?> Pull(RunsFixture f, JiraScenarioState s)
    {
        var item = await ByKeyAsync(f, s, "JRA-1");
        s.Jira.Move("JRA-1", "Review");
        s.Jira.Edit("JRA-1", i => i.Summary = "Kéo về bằng nút");
        var one = await PullAsync(f, item.Id, null);
        var after = await ItemAsync(f, item.Id);
        var link = await LinkAsync(f, f.Workspace, item.Id);
        var project = await PullAsync(f, null, s.Project);
        var all = await PullAsync(f, null, null);
        var links = await CountAsync(f, $"SELECT count(*) FROM tasks_jira.links WHERE workspace_id = '{f.Workspace}'");
        var inProject = await CountAsync(f, $"SELECT count(*) FROM tasks_jira.links l JOIN tasks.items i ON i.workspace_id = l.workspace_id AND i.id = l.item_id "
            + $"WHERE l.workspace_id = '{f.Workspace}' AND i.project_id = '{s.Project}'");
        return Expect(one is { Requested: 1, Updated: 1, Failed: 0, Missing: 0 }, $"pull one: {one}")
            ?? Expect(after.Title == "Kéo về bằng nút" && after.Status == item.Status && after.StatusCategory == item.StatusCategory,
                $"after pull: {after.Title} {after.Status}/{after.StatusCategory}")
            ?? Expect(link is { JiraStatus: "Review", JiraStatusCategory: "todo" }, $"link: {link?.JiraStatus}/{link?.JiraStatusCategory}")
            ?? Expect(project.Requested == inProject && all.Requested == links, $"project {project.Requested}/{inProject}, all {all.Requested}/{links}")
            ?? Expect(all is { Failed: 0, Missing: >= 1 }, $"pull all: {all}");
    }

    private static async Task<string?> OtherWorkspace(RunsFixture f, JiraScenarioState s)
    {
        var other = await WorkspaceAsync(f);
        var item = await ByKeyAsync(f, s, "JRA-2");
        var link = await LinkAsync(f, other, item.Id);
        var list = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new ListJiraTransitionsQuery(other, item.Id)).AsTask()));
        var push = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Send(new PushJiraStatusCommand(other, item.Id, "11")).AsTask()));
        var pull = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Send(new PullJiraStatusCommand(other, item.Id, null)).AsTask()));
        var import = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Send(new ImportJiraIssuesCommand(other, s.Connection, null)).AsTask()));
        var all = await f.As(f.Gina, m => m.Send(new PullJiraStatusCommand(other, null, null)).AsTask());
        return Expect(link is null, $"other workspace sees the link {link?.JiraKey}")
            ?? Expect(list?.Reason == "TASKS_JIRA_LINK_NOT_FOUND" && push?.Reason == "TASKS_JIRA_LINK_NOT_FOUND" && pull?.Reason == "TASKS_JIRA_LINK_NOT_FOUND",
                $"other workspace: list {list?.Reason ?? "visible"}, push {push?.Reason ?? "done"}, pull {pull?.Reason ?? "done"}")
            ?? Expect(import?.Reason == "TASKS_JIRA_CONNECTION_NOT_FOUND", $"other workspace import: {import?.Reason ?? "ran"}")
            ?? Expect(all.Requested == 0, $"other workspace pulled {all.Requested} links")
            ?? Expect(s.Jira.Get("JRA-2").Status == "In Progress", $"Jira moved from another workspace: {s.Jira.Get("JRA-2").Status}");
    }

    private static Task<JiraItemLinkRow?> LinkAsync(RunsFixture f, Guid workspace, Guid itemId) =>
        f.As(f.Frank, m => m.Query(new GetTaskJiraLinkQuery(workspace, itemId)).AsTask());

    private static Task<Copilot.Modules.Tasks.Jira.Sync.JiraPullResult> PullAsync(RunsFixture f, Guid? item, Guid? project) =>
        f.As(f.Gina, m => m.Send(new PullJiraStatusCommand(f.Workspace, item, project)).AsTask());

    private static async Task<(JiraSyncRunRow Run, string? Search)> ImportAsync(RunsFixture f, JiraScenarioState s, string? jql)
    {
        var writes = s.Jira.Writes.Count;
        var run = await f.As(f.Gina, m => m.Send(new ImportJiraIssuesCommand(f.Workspace, s.Connection, jql)).AsTask());
        return (run, s.Jira.Writes.Skip(writes).FirstOrDefault(w => w.Contains("/search/jql", StringComparison.Ordinal)));
    }

    private static async Task<DateTimeOffset?> CursorAsync(RunsFixture f, JiraScenarioState s) =>
        (await f.As(f.Frank, m => m.Query(new ListJiraConnectionsQuery(f.Workspace)).AsTask())).Single(c => c.Id == s.Connection).Cursor;

    private static async Task<Guid> WorkspaceAsync(RunsFixture f)
    {
        var id = Guid.CreateVersion7();
        await using (var conn = new NpgsqlConnection(f.Connection))
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@id, @slug, 'W10 Jira other', now());
                INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@id, @gina, 'admin', now()), (@id, @frank, 'member', now());
                """, conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("slug", "w10-jira-" + id.ToString("N")[..8]);
            cmd.Parameters.AddWithValue("gina", f.Gina);
            cmd.Parameters.AddWithValue("frank", f.Frank);
            await cmd.ExecuteNonQueryAsync();
        }
        foreach (var feature in new[] { TaskFeatures.Core, TaskFeatures.Jira })
            await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(id, feature, true, "")).AsTask());
        return id;
    }
}
