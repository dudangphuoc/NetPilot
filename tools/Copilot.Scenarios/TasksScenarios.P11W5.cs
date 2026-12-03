using Copilot.Cqrs;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Sprints;
using Copilot.Modules.Tasks.Templates;
using Copilot.Modules.Tasks.Views;
using Copilot.Modules.Tasks.Workflows;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksP11W5Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w5_every_template_counts", () => Counts(f));
        yield return new("tasks_p11w5_team_planning_fields", () => TeamPlanning(f));
        yield return new("tasks_p11w5_rejected_create_leaves_nothing", () => Rejected(f));
    }

    private static async Task<string?> Counts(RunsFixture f)
    {
        var templates = await f.As(f.Frank, m => m.Query(new ListTaskProjectTemplatesQuery()).AsTask());
        if (templates.Count != ProjectTemplates.All.Length) return $"templates {templates.Count}";
        foreach (var t in templates)
        {
            var p = await CreateAsync(f, NewKey(), "Dự án mẫu", t.Id);
            try
            {
                var fields = await f.As(f.Frank, m => m.Query(new ListProjectFieldsQuery(p.Id)).AsTask());
                var views = await f.As(f.Frank, m => m.Query(new ListProjectViewsQuery(p.Id)).AsTask());
                var flows = await f.As(f.Frank, m => m.Query(new ListProjectWorkflowsQuery(p.Id)).AsTask());
                var builtins = fields.Count(x => x.Field.Kind == FieldKinds.Builtin);
                var error = Expect(p.Template == t.Id, $"{t.Id}: template {p.Template}")
                    ?? Expect(fields.Count == t.Fields.Length + 8 && builtins == 7, $"{t.Id}: fields {fields.Count}, builtins {builtins}")
                    ?? Expect(views.Count == t.Views.Length && flows.Count == t.Workflows.Length, $"{t.Id}: views {views.Count}, workflows {flows.Count}");
                if (error is not null) return error;
            }
            finally { await DeleteAsync(f, p); }
        }
        return null;
    }

    private static async Task<string?> TeamPlanning(RunsFixture f)
    {
        var p = await CreateAsync(f, NewKey(), "Dự án kế hoạch", "team_planning");
        try
        {
            var fields = await f.As(f.Frank, m => m.Query(new ListProjectFieldsQuery(p.Id)).AsTask());
            var kinds = fields.ToDictionary(x => x.Field.Name, x => x.Field.Kind);
            var iteration = fields.Single(x => x.Field.Name == "Iteration").Field.Id;
            var sprints = await f.As(f.Frank, m => m.Query(new ListTaskSprintsQuery(p.WorkspaceId, p.Id, true)).AsTask());
            var status = fields.Single(x => x.Field.Name == "Status").Options.Select(o => o.Name);
            return Expect(kinds.GetValueOrDefault("Status") == "status" && kinds.GetValueOrDefault("Iteration") == "iteration"
                    && kinds.GetValueOrDefault("Estimate") == "number", $"kinds {string.Join(",", kinds.Select(k => $"{k.Key}={k.Value}"))}")
                ?? Expect(string.Join("|", status) == "Todo|In progress|Done", $"status options {string.Join("|", status)}")
                ?? Expect(sprints.Count(s => s.FieldId == iteration) == 3 && sprints.All(s => s.StartsOn.DayOfWeek == DayOfWeek.Monday),
                    $"iterations {sprints.Count}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Rejected(RunsFixture f)
    {
        var key = NewKey();
        var p = await CreateAsync(f, key, "Dự án gốc", "kanban");
        try
        {
            var name = "Trùng " + Guid.CreateVersion7().ToString("N");
            var dup = await Throws<ValidationException>(() => CreateAsync(f, key, name, "kanban"));
            var bad = await Throws<ValidationException>(() => CreateAsync(f, NewKey(), name, "nope"));
            var left = await CountAsync(f, "SELECT count(*) FROM iam.workspaces WHERE name = @name", name);
            var projects = await CountAsync(f, "SELECT count(*) FROM tasks.projects WHERE name = @name", name);
            return Expect(dup?.Metadata.ContainsKey("key") == true, "duplicate key accepted")
                ?? Expect(bad?.Metadata.ContainsKey("template") == true, "unknown template accepted")
                ?? Expect(left == 0 && projects == 0, $"left behind: workspaces {left}, projects {projects}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static string NewKey() => "T" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f, string key, string name, string template) =>
        f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(key, name, "", template)).AsTask());

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p) =>
        await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());

    private static async Task<long> CountAsync(RunsFixture f, string sql, string name)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("name", name);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
