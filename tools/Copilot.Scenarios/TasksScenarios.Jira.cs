using Copilot.Cqrs;
using Copilot.Data;
using Microsoft.Extensions.DependencyInjection;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.People;
using Copilot.Modules.Tasks.Projects;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksJiraScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        var jira = new FakeJira().Start();
        var state = new JiraScenarioState(jira);
        yield return new("tasks_jira_project_setup", () => SetupAsync(f, state));
        yield return new("tasks_jira_disabled_and_admin_only", () => Gate(f, state));
        yield return new("tasks_jira_imports_issues", () => Import(f, state));
        yield return new("tasks_jira_reimport_no_duplicates", () => Reimport(f, state));
        yield return new("tasks_jira_secret_never_listed", () => Secret(f, state));
        foreach (var s in TasksJiraSyncScenarios.All(f, state)) yield return s;
        foreach (var s in TasksW10JiraScenarios.All(f, state)) yield return s;
        foreach (var s in TasksP11W6Scenarios.All(f, state)) yield return s;
        foreach (var s in TasksJiraPollScenarios.All(f)) yield return s;
        foreach (var s in TasksJiraKeysScenarios.All(f)) yield return s;
        foreach (var s in TasksItemDeleteScenarios.All(f)) yield return s;
        foreach (var s in TasksJiraRepullScenarios.All(f)) yield return s;
        foreach (var s in TasksJiraContentScenarios.All(f)) yield return s;
        yield return new("tasks_jira_cleanup", () => CleanupAsync(f, state));
    }

    private static async Task<string?> SetupAsync(RunsFixture f, JiraScenarioState s)
    {
        var project = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand("JRA", "Jira", "")).AsTask());
        await ProjectJoin.AddMemberAsync(f, f.Gina, f.Frank, project.Id, "frank@copilot.local", "write");
        await ProjectJoin.AddMemberAsync(f, f.Gina, f.Erin, project.Id, "erin@copilot.local", "read");
        s.Workspace = project.WorkspaceId;
        s.Project = project.Id;
        return null;
    }

    private static async Task<string?> CleanupAsync(RunsFixture f, JiraScenarioState s)
    {
        await s.Jira.DisposeAsync();
        if (s.Project != Guid.Empty) await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(s.Project)).AsTask());
        return null;
    }

    public static JiraConnectionSetup Connection(RunsFixture f, JiraScenarioState s, FakeJira jira, Guid? id = null, string? token = null) =>
        new(s.Project, id, "Scenario Jira", jira.BaseUrl, jira.Email, token ?? jira.Token, "project = JRA", FakeJira.StoryPoints, "Task", "", "UTC", true);

    public static async Task<JiraSyncRunRow> RunAsync(RunsFixture f, JiraScenarioState s, Guid connection)
    {
        await f.As(f.Gina, m => m.Send(new RunJiraImportCommand(s.Workspace, connection)).AsTask());
        var runner = f.Get<JiraRunner>();
        var claim = await runner.ClaimAsync(CancellationToken.None) ?? throw new InvalidOperationException("no claim");
        return await runner.RunAsync(claim, CancellationToken.None);
    }

    public static async Task<List<ItemRow>> ItemsAsync(RunsFixture f, JiraScenarioState s, Guid project) =>
        await f.As(f.Frank, m => m.Query(new ListTaskItemsQuery(s.Workspace, project, null, null, null, 200)).AsTask());

    public static async Task<Guid> ProjectAsync(RunsFixture f, JiraScenarioState s, string key) =>
        (await f.InScope(f.Frank, sp => sp.GetRequiredService<IReadSession>().ListProjectsAsync(s.Workspace, CancellationToken.None))).Single(p => p.Key == key).Id;

    private static async Task<string?> Gate(RunsFixture f, JiraScenarioState s)
    {
        var noToken = await Throws<ValidationException>(() => JiraConnect.SaveAsync(f, f.Gina, Connection(f, s, s.Jira) with { ApiToken = null }));
        var order = await Throws<ValidationException>(() => JiraConnect.SaveAsync(f, f.Gina, Connection(f, s, s.Jira) with { Jql = "ORDER BY key" }));
        var member = await Throws<ForbiddenException>(() => JiraConnect.SaveAsync(f, f.Frank, Connection(f, s, s.Jira)));
        return Expect(member?.Reason == "TASKS_PROJECT_ROLE", $"member saved a connection: {member?.Reason ?? "allowed"}")
            ?? Expect(order?.Metadata.ContainsKey("jql") == true, "JQL without a filter accepted")
            ?? Expect(noToken?.Metadata.ContainsKey("api_token") == true, "new connection without token accepted");
    }

    private static async Task<string?> Import(RunsFixture f, JiraScenarioState s)
    {
        var jira = s.Jira;
        jira.Add("JRA", "Đăng nhập bằng SSO", i =>
        {
            i.Description = FakeJira.Issue.Adf("**Quan trọng**", "Dòng hai");
            i.Assignee = "acc-ann";
            i.Labels = [.. Enumerable.Range(0, 60).Select(n => $"label-{n:D2}"), "label-00", new string('x', 120)];
            i.Points = 5m;
        });
        jira.Add("JRA", new string('T', 600), i => { i.Status = "In Progress"; i.Due = "2026-12-24"; i.Estimate = 7200; });
        jira.Add("JRA", "Đã xong", i => { i.Status = "Done"; i.Assignee = null; i.Priority = null; });
        jira.Throttle = 1;
        s.Connection = await JiraConnect.SaveAsync(f, f.Gina, Connection(f, s, jira));
        var account = await JiraConnect.TestAsync(f, s.Project);
        var run = await RunAsync(f, s, s.Connection);
        s.Project = await ProjectAsync(f, s, "JRA");
        var items = (await ItemsAsync(f, s, s.Project)).OrderBy(i => i.Key, StringComparer.Ordinal).ToList();
        var people = await f.As(f.Frank, m => m.Query(new ListTaskPeopleQuery(s.Workspace)).AsTask());
        var events = await f.As(f.Frank, m => m.Query(new ListTaskItemEventsQuery(s.Workspace, items[0].Id, 50)).AsTask());
        var ann = people.SingleOrDefault(p => p.JiraAccountId == "acc-ann");
        return Expect(account == "Copilot Bot", $"test connection: {account}")
            ?? Expect(run is { Status: "succeeded", Created: 3, Failed: 0 }, $"run: {run.Status} created={run.Created} failed={run.Failed} {run.Error}")
            ?? Expect(jira.Requests.Count(r => r.Contains("/search/jql", StringComparison.Ordinal)) == 3, "expected one 429 retry and two pages")
            ?? Expect(items.Select(i => i.Key).SequenceEqual(["JRA-1", "JRA-2", "JRA-3"]), $"keys: {string.Join(",", items.Select(i => i.Key))}")
            ?? Expect(items[0].Labels.Length == 50 && items[0].Labels.All(l => l.Length <= 80), $"labels: {items[0].Labels.Length}")
            ?? Expect(items[0].Description == "**Quan trọng**\n\nDòng hai" && items[0].StoryPoints == 5m, $"description: {items[0].Description}")
            ?? Expect(ann is not null && items[0].AssigneePersonId == ann.Id, "assignee not mapped to a person")
            ?? Expect(items[1] is { Title.Length: 500, StatusCategory: "in_progress", EstimateSeconds: 7200 } && items[1].DueAt?.Day == 24, "issue 2 fields")
            ?? Expect(items[2] is { StatusCategory: "done", Status: "Done", Priority: null, AssigneePersonId: null }, "issue 3 fields")
            ?? Expect(events.Count > 0 && events.All(e => e.Source == "jira"), "events are not sourced jira");
    }

    private static async Task<string?> Reimport(RunsFixture f, JiraScenarioState s)
    {
        var run = await RunAsync(f, s, s.Connection);
        var items = await ItemsAsync(f, s, s.Project);
        var local = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(s.Workspace, "Việc tạo ở Copilot", "", s.Project, null, null, null, null, null, null,
            null, [])).AsTask());
        s.LocalItem = local.Id;
        return Expect(run is { Status: "succeeded", Created: 0, Updated: 0, Unchanged: 3 }, $"rerun: {run.Status} c={run.Created} u={run.Updated} n={run.Unchanged}")
            ?? Expect(items.Count == 3, $"items after rerun: {items.Count}")
            ?? Expect(local.Key == "JRA-4", $"Copilot key after import: {local.Key}");
    }

    private static async Task<string?> Secret(RunsFixture f, JiraScenarioState s)
    {
        var list = await f.As(f.Frank, m => m.Query(new ListJiraConnectionsQuery(s.Workspace)).AsTask());
        await JiraConnect.SaveAsync(f, f.Gina, Connection(f, s, s.Jira, s.Connection, "wrong-token-xyz"));
        var denied = await Throws<PreconditionException>(() => JiraConnect.TestAsync(f, s.Project));
        await JiraConnect.SaveAsync(f, f.Gina, Connection(f, s, s.Jira, s.Connection));
        var restored = await JiraConnect.TestAsync(f, s.Project);
        long plain;
        await using (var conn = new NpgsqlConnection(f.Connection))
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("SELECT count(*) FROM tasks_jira.global_connections WHERE position(convert_to(@t, 'UTF8') in secret) > 0", conn);
            cmd.Parameters.AddWithValue("t", s.Jira.Token);
            plain = (long)(await cmd.ExecuteScalarAsync())!;
        }
        var text = string.Join("|", list.Select(c => c.ToString()));
        return Expect(list.Count == 1 && !text.Contains(s.Jira.Token, StringComparison.Ordinal), "token visible in the listing")
            ?? Expect(denied?.Reason == "TASKS_JIRA_AUTH" && !denied.Message.Contains("wrong-token", StringComparison.Ordinal), $"wrong token: {denied?.Reason}")
            ?? Expect(restored == "Copilot Bot", "token update did not take")
            ?? Expect(plain == 0, "token stored in plain text");
    }

    public static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    public static string? Expect(bool condition, string message) => condition ? null : message;
}
