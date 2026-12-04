using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Public;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksPublicDirectoryScenarios
{
    private static readonly List<Guid> Projects = [];

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_public_directory_lists_only_published", () => Directory(f));
        yield return new("tasks_public_directory_cleanup", () => Cleanup(f));
    }

    private static async Task<string?> Directory(RunsFixture f)
    {
        if (Http() is null) return "COPILOT_PUBLIC_URL is not set; a running host on the scenario database is needed";
        var shown = await ProjectAsync(f, "Directory shown", 3);
        var hidden = await ProjectAsync(f, "Directory hidden", 1);
        var state = await f.As(f.Frank, m => m.Send(new SetProjectPublishCommand(shown.Id, true, false)).AsTask());
        await MarkAsync(f, shown.Id);
        using var response = await Http()!.GetAsync("/api/public/projects");
        var body = await response.Content.ReadAsStringAsync();
        var row = $"\"slug\":\"{state.Slug}\",\"key\":\"{shown.Key}\",\"name\":\"Directory shown\"";
        return Expect(response.IsSuccessStatusCode && response.Headers.CacheControl?.NoStore == true, $"status/cache: {(int)response.StatusCode}")
            ?? Expect(body.Contains(row, StringComparison.Ordinal), $"published project missing: {Cut(body)}")
            ?? Expect(body.Contains("\"total\":3,\"done\":1,\"in_progress\":1", StringComparison.Ordinal), $"progress: {Cut(body)}")
            ?? Expect(!body.Contains(hidden.Key, StringComparison.Ordinal), "unpublished project listed")
            ?? Expect(!body.Contains(shown.Id.ToString(), StringComparison.Ordinal) && !body.Contains("workspace", StringComparison.Ordinal), "private ids leaked");
    }

    private static async Task<ProjectDetailRow> ProjectAsync(RunsFixture f, string name, int items)
    {
        var key = "D" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();
        var p = await f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(key, name, "Directory description", "kanban")).AsTask());
        Projects.Add(p.Id);
        for (var i = 0; i < items; i++)
        {
            var title = $"Directory item {i}";
            await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, title, "", p.Id, null, null, null, null, null, null, null, [])).AsTask());
        }
        return p;
    }

    private static async Task MarkAsync(RunsFixture f, Guid projectId)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            WITH ranked AS (SELECT id, row_number() OVER (ORDER BY created_at, id) AS n FROM tasks.items WHERE project_id = @project)
            UPDATE tasks.items i SET status_category = CASE r.n WHEN 1 THEN 'done' WHEN 2 THEN 'in_progress' ELSE 'todo' END
            FROM ranked r WHERE i.id = r.id;
            """, conn);
        cmd.Parameters.AddWithValue("project", projectId);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<string?> Cleanup(RunsFixture f)
    {
        foreach (var id in Projects) await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(id)).AsTask());
        Projects.Clear();
        return null;
    }

    private static HttpClient? client;

    private static HttpClient? Http() =>
        client ??= Environment.GetEnvironmentVariable("COPILOT_PUBLIC_URL") is { Length: > 0 } url ? new HttpClient { BaseAddress = new Uri(url) } : null;

    private static string Cut(string text) => text.Length > 600 ? text[..600] : text;

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
