using Copilot.Cqrs;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksP11W2Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w2_field_kinds_and_values", () => Kinds(f));
        yield return new("tasks_p11w2_status_outside_options_rejected", () => Status(f));
        yield return new("tasks_p11w2_delete_status_rejected", () => Delete(f));
        yield return new("tasks_p11w2_add_iteration_14_days", () => Iteration(f));
        yield return new("tasks_p11w2_sub_issues_progress", () => SubIssues(f));
    }

    private static async Task<string?> Kinds(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var number = await Field(f, p, "Estimate", "number");
            var date = await Field(f, p, "Target date", "date");
            var text = await Field(f, p, "Note", "text");
            var size = await Field(f, p, "Size", "single_select");
            await Field(f, p, "Progress", "sub_issues_progress");
            await Field(f, p, "Sprint", "iteration");
            var twice = await Throws<ValidationException>(() => Field(f, p, "Sprint 2", "iteration"));
            var builtin = await Throws<ValidationException>(() => Field(f, p, "Title", "builtin"));
            size = await f.As(f.Frank, m => m.Send(new SetFieldOptionsCommand(p.Id, size.Field.Id, [new(null, "S", null, null), new(null, "L", "red", null)])).AsTask());
            var item = await f.As(f.Frank, m => m.Send(Item(p, "Có trường")).AsTask());
            await Set(f, p, item.Id, number.Field.Id, new(null, 3.5m, null, null));
            await Set(f, p, item.Id, date.Field.Id, new(null, null, new DateOnly(2026, 12, 31), null));
            await Set(f, p, item.Id, text.Field.Id, new("ghi chú", null, null, null));
            await Set(f, p, item.Id, size.Field.Id, new(null, null, null, size.Options[1].Id));
            var wrong = await Throws<ValidationException>(() => Set(f, p, item.Id, number.Field.Id, new("x", null, null, null)));
            var data = await f.As(f.Frank, m => m.Query(new ListItemFieldDataQuery(p.WorkspaceId, [item.Id])).AsTask());
            var events = await ScalarAsync<long>(f, "SELECT count(*) FROM tasks.item_events WHERE item_id = @id AND field LIKE 'field:%'", item.Id);
            var listed = await f.As(f.Frank, m => m.Query(new ListProjectFieldsQuery(p.Id)).AsTask());
            return Expect(twice is not null && builtin is not null, "second iteration or builtin field accepted")
                ?? Expect(data.Values.Count == 4 && data.Values.Any(v => v.NumberValue == 3.5m) && data.Values.Any(v => v.OptionId == size.Options[1].Id),
                    $"values: {data.Values.Count}")
                ?? Expect(wrong is not null, "text written into a number field")
                ?? Expect(events == 4, $"field events {events}")
                ?? Expect(listed.Count == 6 && listed.Single(l => l.Field.Kind == "single_select").Options.Count == 2, $"fields listed {listed.Count}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Status(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var status = await StatusField(f, p);
            var item = await f.As(f.Frank, m => m.Send(Item(p, "Trạng thái")).AsTask());
            var bad = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(p.WorkspaceId, item.Id, null,
                new TaskItemFields { Status = "Bogus", StatusCategory = "todo" })).AsTask()));
            var badCreate = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(Item(p, "Sai") with { Status = "Bogus" }).AsTask()));
            var done = await Set(f, p, item.Id, status.Field.Id, new(null, null, null, status.Options[2].Id));
            var typed = await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(p.WorkspaceId, item.Id, null,
                new TaskItemFields { Status = "in progress", StatusCategory = "done" })).AsTask());
            return Expect(item is { Status: "Todo", StatusCategory: "todo" }, $"default status {item.Status}/{item.StatusCategory}")
                ?? Expect(bad?.Metadata.ContainsKey("status") == true && badCreate is not null, "status outside the options accepted")
                ?? Expect(done is { Status: "Done", StatusCategory: "done" }, $"set by option: {done.Status}/{done.StatusCategory}")
                ?? Expect(typed is { Status: "In progress", StatusCategory: "in_progress" }, $"typed status: {typed.Status}/{typed.StatusCategory}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Delete(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var status = await StatusField(f, p);
            var number = await Field(f, p, "Estimate", "number");
            var refused = await Throws<ConflictException>(() => f.As(f.Frank, m => m.Send(new DeleteProjectFieldCommand(p.Id, status.Field.Id)).AsTask()));
            await f.As(f.Frank, m => m.Send(new DeleteProjectFieldCommand(p.Id, number.Field.Id)).AsTask());
            var left = await f.As(f.Frank, m => m.Query(new ListProjectFieldsQuery(p.Id)).AsTask());
            return Expect(refused?.Reason == "TASKS_FIELD_PROTECTED", $"status deleted: {refused?.Reason ?? "allowed"}")
                ?? Expect(left is [{ Field.Kind: "status" }], $"fields left {left.Count}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Iteration(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var field = await Field(f, p, "Iteration", "iteration");
            var first = await f.As(f.Frank, m => m.Send(new AddIterationCommand(p.Id, field.Field.Id, null)).AsTask());
            var second = await f.As(f.Frank, m => m.Send(new AddIterationCommand(p.Id, field.Field.Id, null)).AsTask());
            var item = await f.As(f.Frank, m => m.Send(Item(p, "Lặp")).AsTask());
            var set = await Set(f, p, item.Id, field.Field.Id, new(null, null, null, second.Id));
            return Expect(first.StartsOn.DayOfWeek == DayOfWeek.Monday && first.EndsOn.DayNumber - first.StartsOn.DayNumber == 13 && first.DurationDays == 14,
                    $"first {first.StartsOn}..{first.EndsOn}")
                ?? Expect(second.StartsOn == first.EndsOn.AddDays(1) && second.Name == "Iteration 2" && second.FieldId == field.Field.Id,
                    $"second {second.Name} {second.StartsOn}")
                ?? Expect(set.SprintId == second.Id, "iteration value not stored in sprint_id");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> SubIssues(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var parent = await f.As(f.Frank, m => m.Send(Item(p, "Cha")).AsTask());
            var a = await f.As(f.Frank, m => m.Send(Item(p, "Con A")).AsTask());
            var b = await f.As(f.Frank, m => m.Send(Item(p, "Con B")).AsTask());
            await f.As(f.Frank, m => m.Send(new SetItemParentCommand(p.Id, a.Id, parent.Id)).AsTask());
            await f.As(f.Frank, m => m.Send(new SetItemParentCommand(p.Id, b.Id, parent.Id)).AsTask());
            await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(p.WorkspaceId, a.Id, null, new TaskItemFields { Status = "Done", StatusCategory = "done" })).AsTask());
            var cycle = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new SetItemParentCommand(p.Id, parent.Id, a.Id)).AsTask()));
            var data = await f.As(f.Frank, m => m.Query(new ListItemFieldDataQuery(p.WorkspaceId, [parent.Id, a.Id])).AsTask());
            var progress = data.SubIssues.Single(s => s.ItemId == parent.Id);
            return Expect(progress is { Done: 1, Total: 2 }, $"progress {progress.Done}/{progress.Total}")
                ?? Expect(data.SubIssues.Single(s => s.ItemId == a.Id).ParentId == parent.Id, "child has no parent")
                ?? Expect(cycle is not null, "a cycle was accepted");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<ProjectFieldView> StatusField(RunsFixture f, ProjectDetailRow p)
    {
        var status = await Field(f, p, "Status", "status");
        return await f.As(f.Frank, m => m.Send(new SetFieldOptionsCommand(p.Id, status.Field.Id,
            [new(null, "Todo", "gray", "todo"), new(null, "In progress", "yellow", "in_progress"), new(null, "Done", "green", "done")])).AsTask());
    }

    private static Task<ProjectFieldView> Field(RunsFixture f, ProjectDetailRow p, string name, string kind) =>
        f.As(f.Frank, m => m.Send(new CreateProjectFieldCommand(p.Id, name, kind)).AsTask());

    private static Task<ItemRow> Set(RunsFixture f, ProjectDetailRow p, Guid item, Guid field, FieldValueInput value) =>
        f.As(f.Frank, m => m.Send(new SetItemFieldValueCommand(p.Id, item, field, value)).AsTask());

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f) =>
        f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand("F" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant(), "Dự án trường", "")).AsTask());

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p) =>
        await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());

    private static CreateTaskItemCommand Item(ProjectDetailRow p, string title) =>
        new(p.WorkspaceId, title, "", p.Id, null, null, null, null, null, null, null, []);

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
