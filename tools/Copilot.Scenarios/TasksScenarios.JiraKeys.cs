using Copilot.Cqrs;
using Copilot.Modules.Tasks.Comments;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Global;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Projects;
using Copilot.Security;
using static Copilot.Scenarios.TasksJiraScenarios;

namespace Copilot.Scenarios;

public static class TasksJiraKeysScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_jira_global_without_project_saves_and_tests", () => WithoutProject(f));
        yield return new("tasks_jira_pull_by_key_creates_issue", () => PullByKey(f));
        yield return new("tasks_jira_first_run_is_full_import", () => FirstRunFull(f));
        yield return new("tasks_jira_project_dialog_imports_via_global", () => ProjectImport(f));
        yield return new("tasks_jira_selected_scope_tracks_only_pulled_keys", () => SelectedScope(f));
    }

    private static string Suffix() => Guid.CreateVersion7().ToString("N")[^6..].ToUpperInvariant();

    private static Task<Guid> GlobalAsync(RunsFixture f, FakeJira jira, string name) =>
        f.As(f.Gina, m => m.Send(new SaveGlobalJiraConnectionCommand(null, name, jira.BaseUrl, jira.Email, jira.Token, null)).AsTask(), instanceAdmin: true);

    private static async Task<string?> WithoutProject(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        jira.Add("NPX", "Chưa có project");
        Guid? global = null;
        try
        {
            global = await GlobalAsync(f, jira, "No project " + Suffix());
            var account = await f.As(f.Gina, m => m.Query(new TestGlobalJiraConnectionQuery(global.Value)).AsTask(), instanceAdmin: true);
            var projects = await f.As(f.Gina, m => m.Query(new ListGlobalJiraProjectsQuery(global.Value)).AsTask(), instanceAdmin: true);
            var view = (await f.As(f.Gina, m => m.Query(new ListGlobalJiraConnectionsQuery()).AsTask(), instanceAdmin: true)).Single(g => g.Id == global);
            return Expect(account == "Copilot Bot", $"test without project: {account}")
                ?? Expect(view is { Projects: 0, LastError: "" }, $"global view: {view}")
                ?? Expect(projects.Any(p => p is { Key: "NPX", Name: "Project NPX" }), $"jira projects: {string.Join(",", projects)}");
        }
        finally
        {
            await IntegrationsCleanup.JiraAsync(f.Connection, [], global is { } g ? [g] : []);
        }
    }

    private static async Task<string?> PullByKey(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var p = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand("PSK" + Suffix(), "Pull by key", "")).AsTask());
        Guid? global = null;
        try
        {
            global = await GlobalAsync(f, jira, "Pull " + p.Key);
            await f.As(f.Gina, m => m.Send(new SetProjectJiraCommand(p.Id, global.Value, "ps", "", FakeJira.StoryPoints, "Task", "", "UTC", false)).AsTask());
            jira.Add("PS", "Một");
            jira.Add("PS", "Hai");
            jira.Comment("PS-2", "acc-ann", "Bình luận từ Jira");
            jira.Add("OTH", "Không gắn");
            var routed = await f.As(f.Gina, m => m.Send(new PullJiraIssuesCommand(global, null, "ps-2, PS-99 OTH-1")).AsTask(), instanceAdmin: true);
            var direct = await f.As(f.Gina, m => m.Send(new PullJiraIssuesCommand(null, p.Id, "PS-1")).AsTask());
            return await CheckPullAsync(f, p.Id, p.WorkspaceId, routed, direct);
        }
        finally
        {
            await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
            await IntegrationsCleanup.JiraAsync(f.Connection, [p.WorkspaceId], global is { } g ? [g] : []);
        }
    }

    private static async Task<string?> CheckPullAsync(RunsFixture f, Guid project, Guid workspace, JiraKeyPullResult routed, JiraKeyPullResult direct)
    {
        var jira = await f.As(f.Gina, m => m.Query(new GetProjectJiraQuery(project)).AsTask());
        var items = await f.As(f.Gina, m => m.Query(new ListTaskItemsQuery(workspace, project, null, null, null, 50)).AsTask());
        var two = items.SingleOrDefault(i => i.Key == "PS-2");
        var comments = two is null ? [] : await f.As(f.Gina, m => m.Query(new ListTaskCommentsV2Query(workspace, two.Id, 50)).AsTask());
        return Expect(jira.Jql == "project = \"PS\"" && jira.JiraProjectKey == "PS", $"default JQL: {jira.Jql} key {jira.JiraProjectKey}")
            ?? Expect(jira.SyncScope == JiraSyncScopes.Selected, $"default scope: {jira.SyncScope}")
            ?? Expect(routed is { Requested: 3, Created: 1, Missing: 1, Failed: 1 }, $"routed pull: {routed}")
            ?? Expect(routed.Error.Contains("TASKS_JIRA_ISSUE_NOT_FOUND", StringComparison.Ordinal)
                && routed.Error.Contains("TASKS_JIRA_PROJECT_UNBOUND", StringComparison.Ordinal), $"routed errors: {routed.Error}")
            ?? Expect(direct is { Requested: 1, Created: 1, Failed: 0 }, $"project pull: {direct}")
            ?? Expect(items.Select(i => i.Key).Order(StringComparer.Ordinal).SequenceEqual(["PS-1", "PS-2"]), $"items: {string.Join(",", items.Select(i => i.Key))}")
            ?? Expect(comments.Count == 1, $"comments of PS-2: {comments.Count}");
    }

    private static async Task<string?> FirstRunFull(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var p = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand("FRK" + Suffix(), "First run", "")).AsTask());
        Guid? global = null;
        try
        {
            jira.HonorUpdated = true;
            jira.Add("FRK", "Cũ một");
            jira.Add("FRK", "Cũ hai");
            jira.Advance(60 * 24 * 30);
            jira.Add("FRK", "Mới");
            global = await GlobalAsync(f, jira, "First " + p.Key);
            var connection = await f.As(f.Gina, m => m.Send(new SetProjectJiraCommand(p.Id, global.Value, "FRK", "", "", "Task", "", "UTC", true,
                JiraSyncScopes.All)).AsTask());
            var run = await RunOwnAsync(f, p.WorkspaceId, connection);
            var cursor = (await f.As(f.Gina, m => m.Query(new ListJiraConnectionsQuery(p.WorkspaceId)).AsTask())).Single(c => c.Id == connection).Cursor;
            var jql = jira.Queries.FirstOrDefault() ?? "";
            return Expect(run is { Status: "succeeded", Created: 3 }, $"first run: {run.Status} c={run.Created} {run.Error}")
                ?? Expect(!jql.Contains("updated >=", StringComparison.Ordinal) && jql.Contains("project = \"FRK\"", StringComparison.Ordinal), $"first JQL: {jql}")
                ?? Expect(cursor is not null, "cursor not stored after the first run");
        }
        finally
        {
            await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
            await IntegrationsCleanup.JiraAsync(f.Connection, [p.WorkspaceId], global is { } g ? [g] : []);
        }
    }

    private static async Task<string?> ProjectImport(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var p = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand("PDI" + Suffix(), "Project import", "")).AsTask());
        Guid? global = null;
        try
        {
            jira.Add("PDI", "Một");
            jira.Add("PDI", "Hai");
            global = await GlobalAsync(f, jira, "Dialog " + p.Key);
            var unbound = await Throws<PreconditionException>(() => f.As(f.Gina, m => m.Send(new ImportProjectJiraCommand(p.Id, null)).AsTask()));
            await f.As(f.Gina, m => m.Send(new SetProjectJiraCommand(p.Id, global.Value, "pdi-1156", "", "", "Task", "", "UTC", false,
                JiraSyncScopes.All)).AsTask());
            var run = await f.As(f.Gina, m => m.Send(new ImportProjectJiraCommand(p.Id, null)).AsTask());
            var bound = await f.As(f.Gina, m => m.Query(new GetProjectJiraQuery(p.Id)).AsTask());
            var options = await f.As(f.Gina, m => m.Query(new ListGlobalJiraProjectsQuery(global.Value, p.Id)).AsTask());
            var items = await f.As(f.Gina, m => m.Query(new ListTaskItemsQuery(p.WorkspaceId, p.Id, null, null, null, 50)).AsTask());
            return Expect(unbound?.Reason == "TASKS_JIRA_PROJECT_UNBOUND", $"unbound import: {unbound?.Reason ?? "allowed"}")
                ?? Expect(run is { Status: "succeeded", Created: 2 }, $"dialog import: {run.Status} c={run.Created} {run.Error}")
                ?? Expect(items.Count == 2, $"items: {items.Count}")
                ?? Expect(bound.JiraProjectKey == "PDI", $"issue key not reduced to project key: {bound.JiraProjectKey}")
                ?? Expect(options.Any(o => o.Key == "PDI"), "project admin cannot list Jira projects");
        }
        finally
        {
            await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
            await IntegrationsCleanup.JiraAsync(f.Connection, [p.WorkspaceId], global is { } g ? [g] : []);
        }
    }

    private static async Task<string?> SelectedScope(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var p = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand("SEL" + Suffix(), "Selected scope", "")).AsTask());
        Guid? global = null;
        try
        {
            for (var i = 0; i < 5; i++) jira.Add("PS", $"Issue {i}");
            global = await GlobalAsync(f, jira, "Selected " + p.Key);
            var connection = await f.As(f.Gina, m => m.Send(new SetProjectJiraCommand(p.Id, global.Value, "PS", "", "", "Task", "", "UTC", true)).AsTask());
            var listed = (await f.As(f.Gina, m => m.Query(new ListJiraConnectionsQuery(p.WorkspaceId)).AsTask())).Single(c => c.Id == connection);
            var pulled = await f.As(f.Gina, m => m.Send(new PullJiraIssuesCommand(null, p.Id, "PS-3")).AsTask());
            jira.Edit("PS-3", i => i.Summary = "Issue 2 sửa trên Jira");
            var run = await RunOwnAsync(f, p.WorkspaceId, connection);
            var import = await Throws<PreconditionException>(() => f.As(f.Gina, m => m.Send(new ImportProjectJiraCommand(p.Id, null)).AsTask()));
            var count = await f.As(f.Gina, m => m.Query(new CountGlobalJiraIssuesQuery(global.Value, p.Id, "PS", "")).AsTask());
            var items = await f.As(f.Gina, m => m.Query(new ListTaskItemsQuery(p.WorkspaceId, p.Id, null, null, null, 50)).AsTask());
            var jql = jira.Queries.LastOrDefault() ?? "";
            return Expect(listed.NextRunAt is { } n && n > f.Get<IClock>().UtcNow.AddSeconds(30), $"bind scheduled an immediate run: {listed.NextRunAt}")
                ?? Expect(pulled is { Created: 1 }, $"pull: {pulled}")
                ?? Expect(run is { Status: "succeeded", Created: 0, Updated: 1 }, $"poll run: {run.Status} c={run.Created} u={run.Updated} {run.Error}")
                ?? Expect(jql.StartsWith("(key in (PS-3))", StringComparison.Ordinal), $"poll JQL: {jql}")
                ?? Expect(items.Count == 1 && items[0].Title == "Issue 2 sửa trên Jira", $"items: {string.Join(",", items.Select(i => $"{i.Key}:{i.Title}"))}")
                ?? Expect(import?.Reason == "TASKS_JIRA_SCOPE_SELECTED", $"import in selected scope: {import?.Reason ?? "allowed"}")
                ?? Expect(count == 5, $"approximate count: {count}");
        }
        finally
        {
            await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
            await IntegrationsCleanup.JiraAsync(f.Connection, [p.WorkspaceId], global is { } g ? [g] : []);
        }
    }

    private static async Task<JiraSyncRunRow> RunOwnAsync(RunsFixture f, Guid workspace, Guid connection)
    {
        await f.As(f.Gina, m => m.Send(new RunJiraImportCommand(workspace, connection)).AsTask());
        var runner = f.Get<JiraRunner>();
        for (var i = 0; i < 20; i++)
        {
            var claim = await runner.ClaimAsync(CancellationToken.None) ?? throw new InvalidOperationException("no claim");
            var run = await runner.RunAsync(claim, CancellationToken.None);
            if (claim.ConnectionId == connection) return run;
        }
        throw new InvalidOperationException("the connection was never claimed");
    }
}
