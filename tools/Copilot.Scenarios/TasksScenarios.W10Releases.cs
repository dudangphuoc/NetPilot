using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.History.Releases;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksW10ReleasesScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_w10_task_lists_releases_containing_it", () => Contained(f));
        yield return new("tasks_w10_task_releases_scoped_and_empty_when_history_off", () => Scoped(f));
    }

    private static async Task<string?> Contained(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "w10-rel");
        var (included, first, draft) = await TwoReleasesAsync(f, ws);
        var outside = await NewTaskAsync(f, ws, "Không thuộc release");
        var found = await ListAsync(f, ws, included.Id);
        var none = await ListAsync(f, ws, outside.Id);
        return Expect(found.Select(r => (r.Id, r.Status, r.Version, r.Revision)).SequenceEqual([(draft.Id, "draft", "0.2.0", 0), (first.Id, "published", "0.1.0", 1)]),
                $"releases of the task: {string.Join(",", found.Select(r => $"{r.Version}:{r.Status}:{r.Revision}"))}")
            ?? Expect(found[1].PublishedAt == first.PublishedAt && found[0].PublishedAt is null && found[1].Title == first.Title,
                $"published at {found[1].PublishedAt} vs {first.PublishedAt}, draft {found[0].PublishedAt}")
            ?? Expect(none.Count == 0, $"task outside every release: {none.Count}");
    }

    private static async Task<string?> Scoped(RunsFixture f)
    {
        var (ws, other) = (await WorkspaceAsync(f, "w10-rel-a"), await WorkspaceAsync(f, "w10-rel-b"));
        var (included, _, _) = await TwoReleasesAsync(f, ws);
        var (otherTask, _, _) = await TwoReleasesAsync(f, other);
        var crossed = await ListAsync(f, other, included.Id);
        var crossedBack = await ListAsync(f, ws, otherTask.Id);
        var before = await ListAsync(f, ws, included.Id);
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(ws, TaskFeatures.History, false, "")).AsTask());
        Exception? error = null;
        List<ItemReleaseRow> off = [];
        try { off = await ListAsync(f, ws, included.Id); }
        catch (Exception e) { error = e; }
        return Expect(crossed.Count == 0 && crossedBack.Count == 0, $"other workspace sees {crossed.Count}, back {crossedBack.Count}")
            ?? Expect(before.Count == 2, $"before turning history off: {before.Count}")
            ?? Expect(error is null && off.Count == 0, $"history off: {error?.Message ?? $"{off.Count} releases"}");
    }

    private static async Task<(ItemRow Task, ReleaseRow First, ReleaseRow Draft)>
        TwoReleasesAsync(RunsFixture f, Guid ws)
    {
        var task = await NewTaskAsync(f, ws, "Nằm trong release");
        var saved = await f.As(f.Frank, m => m.Send(new SaveTaskReleaseDraftCommand(ws, null, "0.1.0", "Bản đầu", "# 0.1.0", "", null, null)).AsTask());
        var first = await f.As(f.Gina, m => m.Send(new PublishTaskReleaseCommand(ws, saved.Id)).AsTask());
        await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(ws, task.Id, null, new TaskItemFields { Title = "Nằm trong hai release" })).AsTask());
        var draft = await f.As(f.Frank, m => m.Send(new SaveTaskReleaseDraftCommand(ws, null, "0.2.0", "Bản hai", "# 0.2.0", "", null, null)).AsTask());
        return (task, first, draft);
    }

    private static Task<List<ItemReleaseRow>> ListAsync(RunsFixture f, Guid ws, Guid itemId) =>
        f.As(f.Frank, m => m.Query(new ListTaskItemReleasesQuery(ws, itemId)).AsTask());

    private static async Task<Guid> WorkspaceAsync(RunsFixture f, string slug)
    {
        var id = Guid.CreateVersion7();
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@id, @slug, @slug, now());
            INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@id, @gina, 'admin', now()), (@id, @frank, 'member', now());
            """, conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("slug", slug + "-" + id.ToString("N")[..8]);
        cmd.Parameters.AddWithValue("gina", f.Gina);
        cmd.Parameters.AddWithValue("frank", f.Frank);
        await cmd.ExecuteNonQueryAsync();
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(id, TaskFeatures.Core, true, "")).AsTask());
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(id, TaskFeatures.History, true, "")).AsTask());
        return id;
    }

    private static Task<ItemRow> NewTaskAsync(RunsFixture f, Guid ws, string title) =>
        f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(ws, title, "", null, null, null, null, null, null, null, null, [])).AsTask());

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
