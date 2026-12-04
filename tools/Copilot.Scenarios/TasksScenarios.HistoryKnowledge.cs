using System.Globalization;
using Copilot.Modules.Knowledge.Commands;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.KnowledgeFeed;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksHistoryKnowledgeScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_history_knowledge_month_document_pushed_and_rebuilt", () => Pushed(f));
        yield return new("tasks_history_knowledge_without_connector_skips_other_workspace_blind", () => Isolated(f));
    }

    private static async Task<string?> Pushed(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "history-kn");
        var key = "K" + Guid.CreateVersion7().ToString("N")[^6..].ToUpperInvariant();
        await ExecAsync(f, "INSERT INTO tasks.projects (id, workspace_id, key, name, created_by, created_at, updated_at) VALUES (@id, @ws, @key, 'Tri thức', (SELECT id FROM iam.users ORDER BY created_at, id LIMIT 1), now(), now())",
            ("id", Guid.CreateVersion7()), ("ws", ws), ("key", key));
        var project = await ScalarAsync<Guid>(f, "SELECT id FROM tasks.projects WHERE workspace_id = @ws AND key = @key", ("ws", ws), ("key", key));
        await f.As(f.Gina, m => m.Send(new SaveConnectorCommand(ws, Draft(TimelineKnowledgeSteps.ConnectorName))).AsTask());
        var task = await NewTaskAsync(f, ws, project, "Viết tài liệu tri thức");
        await NewTaskAsync(f, ws, null, "Task không dự án");
        await SettleAsync(f, ws);
        var month = task.UpdatedAt.UtcDateTime.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var (inProject, first) = await DocumentAsync(f, ws, $"tasks-history/{key}/{month}.md");
        var (loose, looseText) = await DocumentAsync(f, ws, $"tasks-history/workspace/{month}.md");
        await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(ws, task.Id, null, new TaskItemFields { Title = "Đã đổi tiêu đề" })).AsTask());
        await SettleAsync(f, ws);
        var (again, second) = await DocumentAsync(f, ws, $"tasks-history/{key}/{month}.md");
        var pending = await PendingAsync(f, ws);
        return Expect(inProject is not null && first.Contains($"**{task.Key}** Viết tài liệu tri thức: created", StringComparison.Ordinal)
                && first.StartsWith($"# Task timeline: project {key}, {month}", StringComparison.Ordinal) && !first.Contains("Task không dự án", StringComparison.Ordinal),
                $"project document {inProject?.ExternalId}: {first}")
            ?? Expect(loose is not null && looseText.Contains("Task không dự án: created", StringComparison.Ordinal), $"workspace document: {looseText}")
            ?? Expect(again?.Id == inProject?.Id && again?.FileId != inProject?.FileId
                && second.Contains($"**{task.Key}** Đã đổi tiêu đề: title", StringComparison.Ordinal) && second.Contains(": created", StringComparison.Ordinal),
                $"rebuilt document: {second}")
            ?? Expect(pending == 0, $"entries still pending: {pending}");
    }

    private static async Task<string?> Isolated(RunsFixture f)
    {
        var (seen, blind) = (await WorkspaceAsync(f, "history-kn-a"), await WorkspaceAsync(f, "history-kn-b"));
        await f.As(f.Gina, m => m.Send(new SaveConnectorCommand(seen, Draft(TimelineKnowledgeSteps.ConnectorName))).AsTask());
        await f.As(f.Gina, m => m.Send(new SaveConnectorCommand(blind, Draft("tasks-history-other"))).AsTask());
        await NewTaskAsync(f, seen, null, "Việc của A");
        await NewTaskAsync(f, blind, null, "Bí mật của B");
        string? error = null;
        try { await RunAsync(f); }
        catch (Exception e) { error = e.Message; }
        var seenDocs = await TimelineSourcesAsync(f, seen);
        var blindDocs = await TimelineSourcesAsync(f, blind);
        var seenText = seenDocs.Count == 1 ? await FileTextAsync(f, seenDocs[0].FileId) : "";
        return Expect(error is null, $"worker failed: {error}")
            ?? Expect(blindDocs.Count == 0 && await PendingAsync(f, blind) > 0, $"without a tasks-history connector: {blindDocs.Count} documents")
            ?? Expect(seenText.Contains("Việc của A", StringComparison.Ordinal) && !seenText.Contains("Bí mật của B", StringComparison.Ordinal),
                $"workspace A document: {seenText}");
    }

    private static ConnectorDraft Draft(string name) => new(null, name, ConnectorKinds.Push, ConnectorScopes.Workspace, new Dictionary<string, string>(), "", "",
        "UTC", true, false, 0);

    private static async Task RunAsync(RunsFixture f)
    {
        var steps = f.Get<TimelineKnowledgeSteps>();
        for (var round = 0; round < 20 && await steps.RunNextAsync(CancellationToken.None); round++) { }
    }

    private static async Task SettleAsync(RunsFixture f, Guid ws)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        await RunAsync(f);
        while (await PendingAsync(f, ws) > 0 && watch.Elapsed < TimeSpan.FromSeconds(90))
        {
            await Task.Delay(500);
            await RunAsync(f);
        }
    }

    private static async Task<(SourceRow? Source, string Text)> DocumentAsync(RunsFixture f, Guid ws, string externalId)
    {
        var source = (await TimelineSourcesAsync(f, ws)).FirstOrDefault(s => s.ExternalId == externalId);
        return (source, source is null ? "" : await FileTextAsync(f, source.FileId));
    }

    private static async Task<List<SourceRow>> TimelineSourcesAsync(RunsFixture f, Guid ws) =>
        [.. (await f.As(f.Gina, m => m.Query(new ListSourcesQuery(ws, "workspace")).AsTask())).Sources
            .Where(s => s.ExternalId?.StartsWith("tasks-history/", StringComparison.Ordinal) == true)];

    private static async Task<string> FileTextAsync(RunsFixture f, Guid fileId)
    {
        var owner = await ScalarAsync<Guid>(f, "SELECT user_id FROM files.files WHERE id = @id", ("id", fileId));
        var file = await f.Get<Copilot.Modules.Files.Storage.FileStore>().GetAsync(owner, fileId, CancellationToken.None);
        return System.Text.Encoding.UTF8.GetString(file.Content);
    }

    private static Task<long> PendingAsync(RunsFixture f, Guid ws) => ScalarAsync<long>(f,
        "SELECT count(*) FROM tasks_history.entries WHERE workspace_id = @ws AND COALESCE(knowledge_revision, 0) <> revision", ("ws", ws));

    private static async Task<Guid> WorkspaceAsync(RunsFixture f, string slug)
    {
        var id = Guid.CreateVersion7();
        await ExecAsync(f, """
            INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@id, @slug, @slug, now());
            INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@id, @gina, 'admin', now()), (@id, @frank, 'member', now());
            """, ("id", id), ("slug", slug + "-" + id.ToString("N")[..8]), ("gina", f.Gina), ("frank", f.Frank));
        return id;
    }

    private static Task<ItemRow> NewTaskAsync(RunsFixture f, Guid ws, Guid? project, string title) =>
        f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(ws, title, "", project, null, null, null, null, null, null, null, [])).AsTask());

    private static async Task ExecAsync(RunsFixture f, string sql, params (string Name, object Value)[] parameters)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<T> ScalarAsync<T>(RunsFixture f, string sql, params (string Name, object Value)[] parameters)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value);
        return (T)(await cmd.ExecuteScalarAsync())!;
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
