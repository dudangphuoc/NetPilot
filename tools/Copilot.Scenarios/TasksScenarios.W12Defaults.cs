using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Timeline;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Sprints;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksW12DefaultsScenarios
{
    private static readonly DateOnly Start = new(2026, 12, 1);
    private static readonly DateOnly End = new(2026, 12, 14);

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        var workspace = Guid.CreateVersion7();
        yield return new("tasks_w12_new_workspace_member_creates_sprint_and_task", () => FreshWorkspace(f, workspace));
        yield return new("tasks_w12_core_off_blocks_then_on_restores", () => CoreToggle(f, workspace));
        yield return new("tasks_w12_jira_off_blocks_only_jira", () => JiraOff(f, workspace));
        yield return new("tasks_w12_member_cannot_change_policy", () => MemberBlocked(f, workspace));
    }

    private static async Task<string?> FreshWorkspace(RunsFixture f, Guid ws)
    {
        await SeedAsync(f, ws);
        var rows = await PolicyRowsAsync(f, ws);
        var policies = await f.As(f.Frank, m => m.Query(new ListTaskPoliciesQuery(ws)).AsTask());
        var sprint = await f.As(f.Frank, m => m.Send(new CreateTaskSprintCommand(ws, null, "Sprint 1", Start, End, "active")).AsTask());
        var task = await CreateAsync(f, ws, "Task đầu tiên", sprint.Id);
        var timeline = await f.As(f.Frank, m => m.Query(new ListTaskTimelineQuery(ws, null, task.Id, null, null, 10)).AsTask());
        var jira = await f.As(f.Frank, m => m.Query(new ListJiraConnectionsQuery(ws)).AsTask());
        var (history, quality) = await WorkersAsync(f, ws);
        return Expect(rows == 0, $"policy rows on a new workspace: {rows}")
            ?? Expect(policies.Count == TaskFeatures.All.Length && policies.All(p => p.Enabled), $"defaults: {Describe(policies)}")
            ?? Expect(sprint.State == "active" && task.SprintId == sprint.Id, $"sprint {sprint.State}, task sprint {task.SprintId}")
            ?? Expect(timeline.Any(e => e.Kind == "task.created") && jira.Count == 0, $"timeline {timeline.Count}, jira {jira.Count}")
            ?? Expect(history && quality, $"workers see the workspace: history={history} quality={quality}")
            ?? Expect(await PolicyRowsAsync(f, ws) == 0, "using tasks wrote a policy row");
    }

    private static async Task<string?> CoreToggle(RunsFixture f, Guid ws)
    {
        await SetAsync(f, ws, TaskFeatures.Core, false);
        var create = await Throws<ForbiddenException>(() => CreateAsync(f, ws, "Khi lõi tắt", null));
        var sprint = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new CreateTaskSprintCommand(ws, null, "x", Start, End, null)).AsTask()));
        var history = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Query(new ListTaskTimelineQuery(ws, null, null, null, null, 10)).AsTask()));
        var policies = await f.As(f.Frank, m => m.Query(new ListTaskPoliciesQuery(ws)).AsTask());
        var (historyWorker, qualityWorker) = await WorkersAsync(f, ws);
        await SetAsync(f, ws, TaskFeatures.Core, true);
        var after = await CreateAsync(f, ws, "Sau khi bật lại", null);
        var (historyBack, qualityBack) = await WorkersAsync(f, ws);
        return Expect(create?.Reason == "TASKS_FEATURE_DISABLED" && sprint?.Reason == "TASKS_FEATURE_DISABLED",
                $"core off: task {create?.Reason ?? "allowed"}, sprint {sprint?.Reason ?? "allowed"}")
            ?? Expect(history?.Reason == "TASKS_FEATURE_DISABLED", $"history while core off: {history?.Reason ?? "allowed"}")
            ?? Expect(policies.Single(p => p.Feature == TaskFeatures.Core).Enabled == false
                && policies.Where(p => p.Feature != TaskFeatures.Core).All(p => p.Enabled), $"policies while core off: {Describe(policies)}")
            ?? Expect(!historyWorker && !qualityWorker, $"workers while core off: history={historyWorker} quality={qualityWorker}")
            ?? Expect(after.Title == "Sau khi bật lại" && historyBack && qualityBack, $"after re-enabling: history={historyBack} quality={qualityBack}");
    }

    private static async Task<string?> JiraOff(RunsFixture f, Guid ws)
    {
        await SetAsync(f, ws, TaskFeatures.Jira, false);
        var jira = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Query(new ListJiraConnectionsQuery(ws)).AsTask()));
        var task = await CreateAsync(f, ws, "Jira tắt, task vẫn chạy", null);
        var timeline = await f.As(f.Frank, m => m.Query(new ListTaskTimelineQuery(ws, null, task.Id, null, null, 10)).AsTask());
        var policies = await f.As(f.Frank, m => m.Query(new ListTaskPoliciesQuery(ws)).AsTask());
        var off = policies.Where(p => !p.Enabled).Select(p => p.Feature).ToArray();
        await SetAsync(f, ws, TaskFeatures.Jira, true);
        var back = await f.As(f.Frank, m => m.Query(new ListJiraConnectionsQuery(ws)).AsTask());
        return Expect(jira?.Reason == "TASKS_FEATURE_DISABLED", $"jira off: {jira?.Reason ?? "allowed"}")
            ?? Expect(timeline.Any(e => e.Kind == "task.created"), $"history while jira off: {timeline.Count}")
            ?? Expect(off.SequenceEqual([TaskFeatures.Jira]), $"switched off: {string.Join(",", off)}")
            ?? Expect(back.Count == 0, "jira did not come back");
    }

    private static async Task<string?> MemberBlocked(RunsFixture f, Guid ws)
    {
        var before = Describe(await f.As(f.Frank, m => m.Query(new ListTaskPoliciesQuery(ws)).AsTask()));
        var off = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new SetTaskPolicyCommand(ws, TaskFeatures.Core, false, "")).AsTask()));
        var sub = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new SetTaskPolicyCommand(ws, TaskFeatures.Jira, false, "")).AsTask()));
        var after = Describe(await f.As(f.Frank, m => m.Query(new ListTaskPoliciesQuery(ws)).AsTask()));
        var task = await CreateAsync(f, ws, "Vẫn tạo được", null);
        return Expect(off?.Reason == "IAM_PERMISSION_DENIED" && sub?.Reason == "IAM_PERMISSION_DENIED",
                $"member SetTaskPolicy: core {off?.Reason ?? "allowed"}, jira {sub?.Reason ?? "allowed"}")
            ?? Expect(before == after, $"policies changed: {before} -> {after}")
            ?? Expect(task.Version == 1, "member lost task access");
    }

    private static Task<ItemRow> CreateAsync(RunsFixture f, Guid ws, string title, Guid? sprint) =>
        f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(ws, title, "", null, null, null, null, null, null, null, null, [], sprint)).AsTask());

    private static Task<bool> SetAsync(RunsFixture f, Guid ws, string feature, bool enabled) =>
        f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(ws, feature, enabled, "")).AsTask());

    private static string Describe(List<FeaturePolicyRow> policies) => string.Join(",", policies.Select(p => $"{p.Feature}={p.Enabled}"));

    private static Task<(bool History, bool Quality)> WorkersAsync(RunsFixture f, Guid ws) => f.InScope(f.Gina, async sp =>
    {
        var policies = sp.GetRequiredService<TaskPolicies>();
        var history = await policies.ListEnabledWorkspacesAsync(TaskFeatures.History, CancellationToken.None);
        var quality = await policies.ListEnabledWorkspacesAsync(TaskFeatures.Quality, CancellationToken.None);
        return (history.Contains(ws), quality.Contains(ws));
    });

    private static async Task<long> PolicyRowsAsync(RunsFixture f, Guid ws)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT count(*) FROM tasks.feature_policies WHERE workspace_id = @ws", conn);
        cmd.Parameters.AddWithValue("ws", ws);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private static async Task SeedAsync(RunsFixture f, Guid ws)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@ws, @slug, 'W12 defaults', now());
            INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@ws, @gina, 'admin', now()), (@ws, @frank, 'member', now());
            """, conn);
        cmd.Parameters.AddWithValue("ws", ws);
        cmd.Parameters.AddWithValue("slug", "w12-" + ws.ToString("N")[..8]);
        cmd.Parameters.AddWithValue("gina", f.Gina);
        cmd.Parameters.AddWithValue("frank", f.Frank);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
