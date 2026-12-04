using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Global;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Projects;
using Copilot.Security;
using static Copilot.Scenarios.TasksJiraScenarios;

namespace Copilot.Scenarios;

public static class TasksJiraPollScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_jira_poll_without_webhook_reads_only_updated", () => Poll(f));
    }

    private static async Task<string?> Poll(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var p = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand("JPL" + Guid.CreateVersion7().ToString("N")[^6..].ToUpperInvariant(), "Jira poll", ""))
            .AsTask());
        Guid? global = null;
        try
        {
            global = await f.As(f.Gina, m => m.Send(new SaveGlobalJiraConnectionCommand(null, "Poll " + p.Key, jira.BaseUrl, jira.Email, jira.Token, null))
                .AsTask(), instanceAdmin: true);
            var connection = await f.As(f.Gina, m => m.Send(new SetProjectJiraCommand(p.Id, global.Value, "JPL", "project = JPL", FakeJira.StoryPoints, "Task",
                "", "UTC", true, JiraSyncScopes.All)).AsTask());
            return await CheckAsync(f, jira, p.WorkspaceId, global.Value, connection);
        }
        finally
        {
            await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
            await IntegrationsCleanup.JiraAsync(f.Connection, [p.WorkspaceId], global is { } g ? [g] : []);
        }
    }

    private static async Task<string?> CheckAsync(RunsFixture f, FakeJira jira, Guid workspace, Guid global, Guid connection)
    {
        jira.Add("JPL", "Một");
        jira.Add("JPL", "Hai");
        jira.Advance(10);
        jira.Add("JPL", "Ba");
        var first = await RunOwnAsync(f, workspace, connection);
        jira.HonorUpdated = true;
        jira.Edit("JPL-1", i => i.Summary = "Một đã sửa");
        var started = f.Get<IClock>().UtcNow;
        var second = await RunOwnAsync(f, workspace, connection);
        var view = (await f.As(f.Gina, m => m.Query(new ListGlobalJiraConnectionsQuery()).AsTask(), instanceAdmin: true)).Single(g => g.Id == global);
        var next = (await f.As(f.Gina, m => m.Query(new ListJiraConnectionsQuery(workspace)).AsTask())).Single(c => c.Id == connection).NextRunAt;
        var jql = jira.Queries.LastOrDefault() ?? "";
        return Expect(view is { Webhook: false, PollMinutes: JiraSchedule.DefaultPollMinutes, LastSyncAt: not null }, $"global view: {view}")
            ?? Expect(first is { Status: "succeeded", Created: 3 }, $"first run: {first.Status} c={first.Created} {first.Error}")
            ?? Expect(second is { Status: "succeeded", Created: 0, Updated: 1, Unchanged: 1 },
                $"incremental run: {second.Status} c={second.Created} u={second.Updated} n={second.Unchanged} {second.Error}")
            ?? Expect(jql.Contains("updated >= \"2026-11-01 08:12\"", StringComparison.Ordinal), $"incremental JQL: {jql}")
            ?? Expect(next is { } n && n <= started.AddMinutes(JiraSchedule.DefaultPollMinutes + 1), $"next run not within the poll interval: {next}");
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
