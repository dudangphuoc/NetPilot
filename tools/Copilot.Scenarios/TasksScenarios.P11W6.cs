using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Status;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;

namespace Copilot.Scenarios;

public static class TasksP11W6Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f, JiraScenarioState s)
    {
        yield return new("tasks_p11w6_two_projects_two_connections", () => TwoProjects(f));
        yield return new("tasks_p11w6_read_member_cannot_save_connection", () => ReadDenied(f, s));
        yield return new("tasks_p11w6_pull_keeps_board_status", () => PullKeepsBoard(f));
    }

    private static async Task<string?> TwoProjects(RunsFixture f)
    {
        await using var jiraA = new FakeJira().Start();
        await using var jiraB = new FakeJira().Start();
        jiraA.Add("AAA", "Việc của A");
        jiraB.Add("BBB", "Việc của B");
        var a = await CreateAsync(f);
        var b = await CreateAsync(f);
        try
        {
            var runA = await ImportAsync(f, a, jiraA);
            var runB = await ImportAsync(f, b, jiraB);
            var itemsA = await ItemsAsync(f, a);
            var itemsB = await ItemsAsync(f, b);
            var connectionsB = await f.As(f.Gina, m => m.Query(new ListJiraConnectionsQuery(b.WorkspaceId)).AsTask());
            return Expect(runA.Created == 1 && runB.Created == 1, $"runs: A c={runA.Created} {runA.Error}, B c={runB.Created} {runB.Error}")
                ?? Expect(itemsA is [{ Title: "Việc của A" } x] && x.ProjectId == a.Id, $"project A: {string.Join(",", itemsA.Select(i => i.Title))}")
                ?? Expect(itemsB is [{ Title: "Việc của B" } y] && y.ProjectId == b.Id, $"project B: {string.Join(",", itemsB.Select(i => i.Title))}")
                ?? Expect(connectionsB.Count == 1, $"project B lists {connectionsB.Count} connections");
        }
        finally
        {
            await DeleteAsync(f, a);
            await DeleteAsync(f, b);
        }
    }

    private static async Task<string?> ReadDenied(RunsFixture f, JiraScenarioState s)
    {
        var read = await Throws<ForbiddenException>(() => JiraConnect.SaveAsync(f, f.Erin, TasksJiraScenarios.Connection(f, s, s.Jira) with { Name = "Đọc" }));
        var listed = await f.As(f.Erin, m => m.Query(new ListJiraConnectionsQuery(s.Workspace)).AsTask());
        return Expect(read?.Reason == "TASKS_PROJECT_ROLE", $"read member saved a connection: {read?.Reason ?? "allowed"}")
            ?? Expect(listed.All(c => c.Name != "Đọc"), "the connection was stored");
    }

    private static async Task<string?> PullKeepsBoard(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var issue = jira.Add("PUL", "Kéo trạng thái");
        var p = await CreateAsync(f);
        try
        {
            await ImportAsync(f, p, jira);
            var before = (await ItemsAsync(f, p)).Single();
            jira.Move(issue.Key, "Done");
            var pull = await f.As(f.Frank, m => m.Send(new PullJiraStatusCommand(p.WorkspaceId, before.Id, null)).AsTask());
            var after = await f.As(f.Frank, m => m.Query(new GetTaskItemQuery(p.WorkspaceId, before.Id)).AsTask());
            var link = await f.As(f.Frank, m => m.Query(new GetTaskJiraLinkQuery(p.WorkspaceId, before.Id)).AsTask());
            return Expect(pull is { Requested: 1, Failed: 0 }, $"pull: {pull}")
                ?? Expect(after.Status == before.Status && after.StatusCategory == before.StatusCategory, $"board status moved: {before.Status} -> {after.Status}")
                ?? Expect(link?.JiraStatus == "Done", $"link status: {link?.JiraStatus}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<ProjectDetailRow> CreateAsync(RunsFixture f)
    {
        var key = "J" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();
        var project = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand(key, "Jira theo project", "")).AsTask());
        await f.As(f.Gina, m => m.Send(new SetProjectMemberCommand(project.Id, "frank@copilot.local", "write")).AsTask());
        return project;
    }

    private static async Task<Copilot.Modules.Tasks.Jira.Persistence.JiraSyncRunRow> ImportAsync(RunsFixture f, ProjectDetailRow p, FakeJira jira)
    {
        var connection = await JiraConnect.SaveAsync(f, f.Gina, new JiraConnectionSetup(p.Id, null, "Jira " + p.Key, jira.BaseUrl, jira.Email,
            jira.Token, "project is not EMPTY", FakeJira.StoryPoints, "Task", "", "UTC", false));
        return await f.As(f.Frank, m => m.Send(new ImportJiraIssuesCommand(p.WorkspaceId, connection, null)).AsTask());
    }

    private static Task<List<ItemRow>> ItemsAsync(RunsFixture f, ProjectDetailRow p) =>
        f.As(f.Frank, m => m.Query(new ListTaskItemsQuery(p.WorkspaceId, p.Id, null, null, null, 200)).AsTask());

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p)
    {
        await JiraConnect.CleanupAsync(f, p.Id, p.WorkspaceId);
        await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
