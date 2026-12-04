using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Bot;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Templates;
using Copilot.Modules.Tasks.Views;
using Copilot.Modules.Tasks.Workflows;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksP13W6Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p13w6_list_newest_first_with_counts", () => Listing(f));
        yield return new("tasks_p13w6_duplicate_open_items_members_as_invites", () => Duplicate(f));
        yield return new("tasks_p13w6_duplicate_keeps_global_jira", () => Connections(f));
        yield return new("tasks_p13w6_user_template_and_roles", () => UserTemplate(f));
    }

    private static async Task<string?> Listing(RunsFixture f)
    {
        var created = new List<ProjectDetailRow>();
        try
        {
            for (var i = 0; i < 3; i++) created.Add(await CreateAsync(f, $"Danh sách {i}", i == 0 ? ProjectTemplates.WeeklyDelivery : "blank_table"));
            var first = created[0];
            var open = await ItemAsync(f, first, "Mở", false);
            var late = await ItemAsync(f, first, "Trễ", false);
            await ItemAsync(f, first, "Xong", true);
            await HealthAsync(f, first, open, "On track");
            await HealthAsync(f, first, late, "Late");
            var listed = await f.As(f.Frank, m => m.Query(new ListTaskProjectsQuery()).AsTask());
            var mine = listed.Where(p => created.Any(c => c.Id == p.Id)).Select(p => p.Id).ToList();
            var row = listed.Single(p => p.Id == first.Id);
            var empty = listed.Single(p => p.Id == created[1].Id);
            return Expect(mine.SequenceEqual(created.Select(c => c.Id).Reverse()), "list is not newest first")
                ?? Expect(row is { OpenItems: 2, Health: "Late", Published: false }, $"counts: open {row.OpenItems}, health '{row.Health}'")
                ?? Expect(empty is { OpenItems: 0, Health: "" }, $"empty project: open {empty.OpenItems}, health '{empty.Health}'");
        }
        finally { foreach (var p in created) await DeleteAsync(f, p); }
    }

    private static async Task<string?> Duplicate(RunsFixture f)
    {
        var source = await CreateAsync(f, "Nguồn nhân bản", ProjectTemplates.WeeklyDelivery);
        ProjectDetailRow? copy = null;
        try
        {
            await ProjectJoin.AddMemberAsync(f, f.Frank, f.Erin, source.Id, "erin@copilot.local", "write");
            var open = await ItemAsync(f, source, "Việc mở", false);
            await ItemAsync(f, source, "Việc mở 2", false);
            await ItemAsync(f, source, "Việc xong", true);
            await HealthAsync(f, source, open, "At risk");
            await f.As(f.Frank, m => m.Send(new SaveProjectBotJobCommand(source.Id, "daily_digest", "0 8 * * *", "UTC", true, null)).AsTask());
            copy = await f.As(f.Frank, m => m.Send(new DuplicateTaskProjectCommand(source.Id, NewKey("D"), "Bản sao", true, true, false)).AsTask());
            var (sf, cf) = (await FieldsAsync(f, source), await FieldsAsync(f, copy));
            var (sv, cv) = (await ViewsAsync(f, source), await ViewsAsync(f, copy));
            var (sw, cw) = (await FlowsAsync(f, source), await FlowsAsync(f, copy));
            var items = await f.As(f.Frank, m => m.Query(new ListTaskItemsQuery(copy.WorkspaceId, copy.Id, null, null, null, 200)).AsTask());
            var jobs = await f.As(f.Frank, m => m.Query(new ListProjectBotJobsQuery(copy.Id)).AsTask());
            var invites = await f.As(f.Frank, m => m.Query(new ListProjectInvitesQuery(copy.Id)).AsTask());
            var members = await f.As(f.Frank, m => m.Query(new ListProjectMembersQuery(copy.Id)).AsTask());
            var health = await ScalarAsync<string>(f, """
                SELECT o.name FROM tasks.item_field_values v JOIN tasks.field_options o ON o.id = v.option_id
                JOIN tasks.project_fields pf ON pf.id = v.field_id WHERE pf.project_id = @id AND pf.name = 'Health'
                """, copy.Id);
            var row = (await f.As(f.Frank, m => m.Query(new ListTaskProjectsQuery()).AsTask())).Single(p => p.Id == copy.Id);
            return Expect(cf.Count == sf.Count && cv.Count == sv.Count && cw.Count == sw.Count,
                    $"structure: fields {cf.Count}/{sf.Count}, views {cv.Count}/{sv.Count}, workflows {cw.Count}/{sw.Count}")
                ?? Expect(items.Count == 2 && items.All(i => i.StatusCategory != "done") && items.All(i => i.Key.StartsWith(copy.Key + "-")),
                    $"items: {string.Join(", ", items.Select(i => $"{i.Key} {i.StatusCategory}"))}")
                ?? Expect(health == "At risk" && row.Health == "At risk" && row.OpenItems == 2, $"field values: health '{health}', list '{row.Health}' {row.OpenItems}")
                ?? Expect(jobs.Count == 1 && jobs.All(j => !j.Enabled), $"bot jobs: {string.Join(", ", jobs.Select(j => $"{j.Kind} {j.Enabled}"))}")
                ?? Expect(invites.Any(i => i.Email == "erin@copilot.local" && i.State == ProjectInvites.Pending), "erin got no invite")
                ?? Expect(members.All(m => m.UserId != f.Erin) && members.Any(m => m.UserId == f.Frank && m.Role == "owner"), "erin was added directly");
        }
        finally
        {
            if (copy is not null) await DeleteAsync(f, copy);
            await DeleteAsync(f, source);
        }
    }

    private static async Task<string?> Connections(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var source = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand(NewKey("J"), "Nguồn Jira", "P13W6", "blank_table")).AsTask());
        ProjectDetailRow? copy = null;
        try
        {
            await JiraConnect.SaveAsync(f, f.Gina, new JiraConnectionSetup(source.Id, null, "Jira " + source.Key, jira.BaseUrl, jira.Email, jira.Token,
                "project = AAA", FakeJira.StoryPoints, "Task", "", "UTC", false));
            copy = await f.As(f.Gina, m => m.Send(new DuplicateTaskProjectCommand(source.Id, NewKey("C"), "Bản sao Jira", false, false, true)).AsTask());
            const string Global = "SELECT coalesce((SELECT global_connection_id::text FROM tasks_jira.connections WHERE workspace_id = @id LIMIT 1), '')";
            var a = await ScalarAsync<string>(f, Global, source.WorkspaceId);
            var b = await ScalarAsync<string>(f, Global, copy.WorkspaceId);
            var jql = await ScalarAsync<string>(f, "SELECT coalesce((SELECT jql FROM tasks_jira.connections WHERE workspace_id = @id LIMIT 1), '')", copy.WorkspaceId);
            return Expect(a.Length > 0 && b == a, $"global connection: source '{a}', copy '{b}'")
                ?? Expect(jql == "project = AAA", $"jql '{jql}'");
        }
        finally
        {
            if (copy is not null)
            {
                await IntegrationsCleanup.JiraAsync(f.Connection, [copy.WorkspaceId], []);
                await DeleteAsync(f, copy, f.Gina);
            }
            await JiraConnect.CleanupAsync(f, source.Id, source.WorkspaceId);
            await DeleteAsync(f, source, f.Gina);
        }
    }

    private static async Task<string?> UserTemplate(RunsFixture f)
    {
        var source = await CreateAsync(f, "Nguồn mẫu", ProjectTemplates.WeeklyDelivery);
        ProjectDetailRow? fromTemplate = null;
        try
        {
            await ProjectJoin.AddMemberAsync(f, f.Frank, f.Erin, source.Id, "erin@copilot.local", "write");
            await ItemAsync(f, source, "Không chép", false);
            var template = await f.As(f.Frank, m => m.Send(new SaveProjectAsTemplateCommand(source.Id, "Mẫu tuần")).AsTask());
            var listed = await f.As(f.Frank, m => m.Query(new ListTaskProjectTemplatesQuery()).AsTask());
            fromTemplate = await f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(NewKey("U"), "Từ mẫu", "", null, Guid.Parse(template.Id))).AsTask());
            var fields = await FieldsAsync(f, fromTemplate);
            var items = await f.As(f.Frank, m => m.Query(new ListTaskItemsQuery(fromTemplate.WorkspaceId, fromTemplate.Id, null, null, null, 200)).AsTask());
            var dup = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new DuplicateTaskProjectCommand(source.Id, NewKey("X"), "Không được", false,
                false, false)).AsTask()));
            var save = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new SaveProjectAsTemplateCommand(source.Id, "Không được")).AsTask()));
            var foreign = await Throws<NotFoundException>(() => f.As(f.Erin, m => m.Send(new CreateTaskProjectCommand(NewKey("Y"), "Không được", "", null,
                Guid.Parse(template.Id))).AsTask()));
            return Expect(template.Kind == ProjectTemplates.UserKind && listed.Any(t => t.Id == template.Id && t.Kind == ProjectTemplates.UserKind),
                    "the user template is not listed")
                ?? Expect(fields.Count == (await FieldsAsync(f, source)).Count && fields.Any(x => x.Field.Name == "Health"), $"fields {fields.Count}")
                ?? Expect(items.Count == 0, $"items {items.Count}")
                ?? Expect(dup?.Reason == "TASKS_PROJECT_ROLE" && save?.Reason == "TASKS_PROJECT_ROLE", $"write role: duplicate {dup?.Reason}, save {save?.Reason}")
                ?? Expect(foreign?.Reason == "TASKS_TEMPLATE_NOT_FOUND", $"other user's template: {foreign?.Reason ?? "created"}");
        }
        finally
        {
            if (fromTemplate is not null) await DeleteAsync(f, fromTemplate);
            await DeleteAsync(f, source);
        }
    }

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f, string name, string template) =>
        f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(NewKey("R"), name, "P13W6", template)).AsTask());

    private static string NewKey(string prefix) => prefix + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();

    private static async Task<ItemRow> ItemAsync(RunsFixture f, ProjectDetailRow p, string title, bool done)
    {
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, title, "", p.Id, null, null, null, null, null, null, null, []))
            .AsTask());
        if (!done) return item;
        var status = (await FieldsAsync(f, p)).Single(x => x.Field.Kind == FieldKinds.Status);
        var option = status.Options.Single(o => o.Name == "Done");
        return await f.As(f.Frank, m => m.Send(new SetItemFieldValueCommand(p.Id, item.Id, status.Field.Id, new FieldValueInput(null, null, null, option.Id)))
            .AsTask());
    }

    private static async Task HealthAsync(RunsFixture f, ProjectDetailRow p, ItemRow item, string value)
    {
        var field = (await FieldsAsync(f, p)).Single(x => x.Field.Name == "Health");
        var option = field.Options.Single(o => o.Name == value);
        await f.As(f.Frank, m => m.Send(new SetItemFieldValueCommand(p.Id, item.Id, field.Field.Id, new FieldValueInput(null, null, null, option.Id))).AsTask());
    }

    private static Task<List<ProjectFieldView>> FieldsAsync(RunsFixture f, ProjectDetailRow p) =>
        f.As(f.Frank, m => m.Query(new ListProjectFieldsQuery(p.Id)).AsTask());

    private static Task<List<ProjectView>> ViewsAsync(RunsFixture f, ProjectDetailRow p) =>
        f.As(f.Frank, m => m.Query(new ListProjectViewsQuery(p.Id)).AsTask());

    private static Task<List<ProjectWorkflow>> FlowsAsync(RunsFixture f, ProjectDetailRow p) =>
        f.As(f.Frank, m => m.Query(new ListProjectWorkflowsQuery(p.Id)).AsTask());

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p, Guid? owner = null)
    {
        await ExecAsync(f, """
            DELETE FROM tasks.user_project_templates WHERE source_project_id = @id;
            DELETE FROM tasks.project_access_audit WHERE project_id = @id;
            DELETE FROM tasks.project_join_requests WHERE project_id = @id;
            DELETE FROM tasks.project_invites WHERE project_id = @id;
            """, p.Id);
        await f.As(owner ?? f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
    }

    private static async Task ExecAsync(RunsFixture f, string sql, Guid id)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<T> ScalarAsync<T>(RunsFixture f, string sql, Guid id)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);
        return (T)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
