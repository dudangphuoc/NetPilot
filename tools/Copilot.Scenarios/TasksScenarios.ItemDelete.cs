using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Global;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Projects;
using static Copilot.Scenarios.TasksJiraScenarios;

namespace Copilot.Scenarios;

public static class TasksItemDeleteScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_delete_items_and_jira_out_of_scope_cleanup", () => DeleteAndCleanup(f));
    }

    private static async Task<string?> DeleteAndCleanup(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var p = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand("DEL" + Guid.CreateVersion7().ToString("N")[^6..].ToUpperInvariant(), "Delete", "")).AsTask());
        Guid? global = null;
        try
        {
            for (var i = 0; i < 5; i++) jira.Add("PS", $"Issue {i}");
            global = await f.As(f.Gina, m => m.Send(new SaveGlobalJiraConnectionCommand(null, "Delete " + p.Key, jira.BaseUrl, jira.Email, jira.Token, null)).AsTask(),
                instanceAdmin: true);
            var connection = await f.As(f.Gina, m => m.Send(new SetProjectJiraCommand(p.Id, global.Value, "PS", "", "", "Task", "", "UTC", false,
                JiraSyncScopes.All)).AsTask());
            await f.As(f.Gina, m => m.Send(new ImportProjectJiraCommand(p.Id, null)).AsTask());
            var all = JiraScopeError(await Throws<PreconditionException>(() => CleanupAsync(f, p.Id, "PS-1", true)));
            await f.As(f.Gina, m => m.Send(new SetProjectJiraCommand(p.Id, global.Value, "PS", "", "", "Task", "", "UTC", true,
                JiraSyncScopes.Selected)).AsTask());
            var preview = await CleanupAsync(f, p.Id, "ps-1, PS-2", true);
            var afterPreview = await ItemsAsync(f, p.WorkspaceId, p.Id);
            var cleaned = await CleanupAsync(f, p.Id, "PS-1 PS-2", false);
            var afterCleanup = await ItemsAsync(f, p.WorkspaceId, p.Id);
            return Expect(all == "TASKS_JIRA_SCOPE_ALL", $"cleanup in scope all: {all}")
                ?? Expect(preview is { Count: 3 } && preview.SampleKeys.SequenceEqual(["PS-3", "PS-4", "PS-5"]), $"preview: {preview.Count} {string.Join(",", preview.SampleKeys)}")
                ?? Expect(afterPreview.Count == 5, $"dry run deleted: {afterPreview.Count}")
                ?? Expect(cleaned.Count == 3, $"cleanup: {cleaned.Count}")
                ?? Expect(afterCleanup.Select(i => i.Key).Order(StringComparer.Ordinal).SequenceEqual(["PS-1", "PS-2"]),
                    $"after cleanup: {string.Join(",", afterCleanup.Select(i => i.Key))}")
                ?? await PollAndDeleteAsync(f, jira, p.WorkspaceId, p.Id, connection, afterCleanup);
        }
        finally
        {
            await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
            await IntegrationsCleanup.JiraAsync(f.Connection, [p.WorkspaceId], global is { } g ? [g] : []);
        }
    }

    private static async Task<string?> PollAndDeleteAsync(RunsFixture f, FakeJira jira, Guid workspace, Guid project, Guid connection,
        List<Copilot.Modules.Tasks.Persistence.ItemRow> live)
    {
        await f.As(f.Gina, m => m.Send(new RunJiraImportCommand(workspace, connection)).AsTask());
        JiraSyncRunRow? run = null;
        var runner = f.Get<JiraRunner>();
        var before = jira.Queries.Count;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (run is null && watch.Elapsed < TimeSpan.FromSeconds(60))
        {
            var claim = await runner.ClaimAsync(CancellationToken.None);
            if (claim is null)
            {
                if (jira.Queries.Count > before) break;
                await Task.Delay(500);
                continue;
            }
            var r = await runner.RunAsync(claim, CancellationToken.None);
            if (claim.ConnectionId == connection) run = r;
        }
        var polled = run is not null || jira.Queries.Count > before;
        var jql = jira.Queries.LastOrDefault() ?? "";
        var afterPoll = await ItemsAsync(f, workspace, project);
        var reader = await Throws<NotFoundException>(() => f.As(f.Frank, m => m.Send(new DeleteTaskItemsCommand(project, [live[0].Id])).AsTask()));
        var deleted = await f.As(f.Gina, m => m.Send(new DeleteTaskItemsCommand(project, [live[0].Id, live[0].Id])).AsTask());
        var again = await f.As(f.Gina, m => m.Send(new DeleteTaskItemsCommand(project, [live[0].Id])).AsTask());
        var gone = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new GetTaskItemQuery(workspace, live[0].Id)).AsTask()));
        var left = await ItemsAsync(f, workspace, project);
        return Expect(polled && (run is null || run is { Status: "succeeded", Created: 0 }), $"poll after cleanup: {polled} {run?.Status} c={run?.Created} {run?.Error}")
            ?? Expect(!jql.Contains("PS-3", StringComparison.Ordinal) && jql.Contains("PS-1", StringComparison.Ordinal), $"poll JQL still tracks deleted keys: {jql}")
            ?? Expect(afterPoll.Count == 2, $"poll brought deleted tasks back: {afterPoll.Count}")
            ?? Expect(reader is not null, "a non-member deleted a task")
            ?? Expect(deleted == 1 && again == 0, $"delete counts: {deleted} then {again}")
            ?? Expect(gone is not null, "deleted task still readable")
            ?? Expect(left.Count == 1 && left[0].Id != live[0].Id, $"list after delete: {left.Count}");
    }

    private static Task<JiraCleanupResult> CleanupAsync(RunsFixture f, Guid project, string keep, bool dryRun) =>
        f.As(f.Gina, m => m.Send(new CleanupProjectJiraCommand(project, keep, dryRun)).AsTask());

    private static Task<List<Copilot.Modules.Tasks.Persistence.ItemRow>> ItemsAsync(RunsFixture f, Guid workspace, Guid project) =>
        f.As(f.Gina, m => m.Query(new ListTaskItemsQuery(workspace, project, null, null, null, 50)).AsTask());

    private static string JiraScopeError(PreconditionException? e) => e?.Reason ?? "allowed";
}
