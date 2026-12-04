using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Global;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using static Copilot.Scenarios.TasksJiraScenarios;

namespace Copilot.Scenarios;

public static class TasksJiraRepullScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_jira_pull_by_key_recreates_deleted_task_and_follows_project", () => Repull(f));
    }

    private static string Suffix() => Guid.CreateVersion7().ToString("N")[^6..].ToUpperInvariant();

    private static async Task<string?> Repull(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var a = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand("RPA" + Suffix(), "Repull A", "")).AsTask());
        ProjectDetailRow? b = null;
        var aDeleted = false;
        Guid? global = null;
        try
        {
            jira.Add("PS", "Repull issue");
            global = await f.As(f.Gina, m => m.Send(new SaveGlobalJiraConnectionCommand(null, "Repull " + a.Key, jira.BaseUrl, jira.Email, jira.Token, null)).AsTask(),
                instanceAdmin: true);
            var problem = await SameProjectAsync(f, jira, a, global.Value);
            if (problem is not null) return problem;
            b = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand("RPB" + Suffix(), "Repull B", "")).AsTask());
            await f.As(f.Gina, m => m.Send(new SetProjectJiraCommand(b.Id, global.Value, "PS", "", "", "Task", "", "UTC", false, JiraSyncScopes.All)).AsTask());
            await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(a.Id)).AsTask());
            aDeleted = true;
            var routed = await f.As(f.Gina, m => m.Send(new PullJiraIssuesCommand(global, null, "PS-1")).AsTask(), instanceAdmin: true);
            var inB = await ItemsAsync(f, b.WorkspaceId, b.Id);
            return Expect(routed.Items is [{ Key: "PS-1", Outcome: "created" }], $"routed pull after project delete: {Show(routed)}")
                ?? Expect(inB is [{ Title: "Repull issue edited" }], $"tasks in B: {inB.Count}");
        }
        finally
        {
            if (!aDeleted) await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(a.Id)).AsTask());
            if (b is not null) await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(b.Id)).AsTask());
            await IntegrationsCleanup.JiraAsync(f.Connection, b is null ? [a.WorkspaceId] : [a.WorkspaceId, b.WorkspaceId], global is { } g ? [g] : []);
        }
    }

    private static async Task<string?> SameProjectAsync(RunsFixture f, FakeJira jira, ProjectDetailRow a, Guid global)
    {
        var connection = await f.As(f.Gina, m => m.Send(new SetProjectJiraCommand(a.Id, global, "PS", "", "", "Task", "", "UTC", false,
            JiraSyncScopes.All)).AsTask());
        var first = await PullAsync(f, a.Id);
        var created = await ItemsAsync(f, a.WorkspaceId, a.Id);
        var deleted = created.Count == 1 ? await f.As(f.Gina, m => m.Send(new DeleteTaskItemsCommand(a.Id, [created[0].Id])).AsTask()) : 0;
        jira.Edit("PS-1", i => i.Summary = "Repull issue edited");
        var polled = await PollAsync(f, jira, a.WorkspaceId, connection);
        var afterPoll = await ItemsAsync(f, a.WorkspaceId, a.Id);
        var again = await PullAsync(f, a.Id);
        var revived = await ItemsAsync(f, a.WorkspaceId, a.Id);
        var third = await PullAsync(f, a.Id);
        var stable = await ItemsAsync(f, a.WorkspaceId, a.Id);
        return Expect(first.Items is [{ Key: "PS-1", Outcome: "created" }], $"first pull: {Show(first)}")
            ?? Expect(deleted == 1, $"delete count: {deleted}")
            ?? Expect(polled, "the poll did not run")
            ?? Expect(afterPoll.Count == 0, $"poll brought the deleted task back: {afterPoll.Count}")
            ?? Expect(again.Items is [{ Key: "PS-1", Outcome: "created" } r] && r.Reason.Contains("deleted", StringComparison.Ordinal) && again.Created == 1,
                $"pull after delete: {Show(again)}")
            ?? Expect(revived is [{ Title: "Repull issue edited" } x] && x.Id != created[0].Id, $"after repull: {string.Join(",", revived.Select(i => i.Title))}")
            ?? Expect(third.Items is [{ Outcome: "unchanged" or "updated" }] && stable.Count == 1, $"third pull: {Show(third)} items {stable.Count}");
    }

    private static async Task<bool> PollAsync(RunsFixture f, FakeJira jira, Guid workspace, Guid connection)
    {
        var before = jira.Queries.Count;
        await f.As(f.Gina, m => m.Send(new RunJiraImportCommand(workspace, connection)).AsTask());
        var runner = f.Get<JiraRunner>();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (watch.Elapsed < TimeSpan.FromSeconds(60))
        {
            var claim = await runner.ClaimAsync(CancellationToken.None);
            if (claim is null)
            {
                if (jira.Queries.Count > before) return true;
                await Task.Delay(500);
                continue;
            }
            await runner.RunAsync(claim, CancellationToken.None);
            if (claim.ConnectionId == connection) return true;
        }
        return jira.Queries.Count > before;
    }

    private static Task<JiraKeyPullResult> PullAsync(RunsFixture f, Guid project) =>
        f.As(f.Gina, m => m.Send(new PullJiraIssuesCommand(null, project, "PS-1")).AsTask());

    private static Task<List<ItemRow>> ItemsAsync(RunsFixture f, Guid workspace, Guid project) =>
        f.As(f.Gina, m => m.Query(new ListTaskItemsQuery(workspace, project, null, null, null, 50)).AsTask());

    private static string Show(JiraKeyPullResult r) =>
        $"c={r.Created} u={r.Updated} k={r.Unchanged} f={r.Failed} [{string.Join("; ", r.Items.Select(i => $"{i.Key} {i.Outcome} {i.Reason}"))}] {r.Error}";
}
