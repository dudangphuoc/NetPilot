using Copilot.Cqrs;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Views;

namespace Copilot.Scenarios;

public static class TasksP11W3Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w3_board_columns_from_status", () => Board(f));
        yield return new("tasks_p11w3_filter_current_iteration", () => CurrentIteration(f));
        yield return new("tasks_p11w3_roadmap_by_date_fields", () => Roadmap(f));
        yield return new("tasks_p11w3_bad_filter_and_last_view", () => BadFilter(f));
    }

    private static async Task<string?> Board(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var status = await StatusField(f, p);
            var a = await f.As(f.Frank, m => m.Send(Item(p, "Một")).AsTask());
            await f.As(f.Frank, m => m.Send(Item(p, "Hai")).AsTask());
            await Set(f, p, a.Id, status.Field.Id, new(null, null, null, status.Options[2].Id));
            var board = await View(f, p, "Board", "board", null);
            var page = await Items(f, p, board);
            var table = await Items(f, p, await View(f, p, "Open", "table", new ViewConfig(Filter: "is:open status:todo")));
            return Expect(page.Groups.Count == 3 && page.Groups.Select(g => g.Name).SequenceEqual(["Todo", "In progress", "Done"]),
                    $"columns {string.Join(",", page.Groups.Select(g => g.Name))}")
                ?? Expect(page.Groups[0].Items.Count == 1 && page.Groups[2].Items.Single().Item.Id == a.Id, "items in the wrong column")
                ?? Expect(table.Groups is [{ Items: [{ Item.Title: "Hai" }] }], $"table filter rows {table.Groups.Sum(g => g.Items.Count)}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> CurrentIteration(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var field = await Field(f, p, "Iteration", "iteration");
            var now = await f.As(f.Frank, m => m.Send(new AddIterationCommand(p.Id, field.Field.Id, null)).AsTask());
            var next = await f.As(f.Frank, m => m.Send(new AddIterationCommand(p.Id, field.Field.Id, null)).AsTask());
            var a = await f.As(f.Frank, m => m.Send(Item(p, "Bây giờ")).AsTask());
            var b = await f.As(f.Frank, m => m.Send(Item(p, "Sau")).AsTask());
            await f.As(f.Frank, m => m.Send(Item(p, "Chưa xếp")).AsTask());
            await Set(f, p, a.Id, field.Field.Id, new(null, null, null, now.Id));
            await Set(f, p, b.Id, field.Field.Id, new(null, null, null, next.Id));
            var current = await Items(f, p, await View(f, p, "Current", "table", new ViewConfig(Filter: "iteration:@current")));
            var grouped = await Items(f, p, await View(f, p, "By iteration", "table", new ViewConfig(GroupBy: field.Field.Id.ToString())));
            return Expect(current.Groups is [{ Items: [{ Item.Title: "Bây giờ" }] }], $"current rows {current.Groups.Sum(g => g.Items.Count)}")
                ?? Expect(grouped.Groups.Select(g => g.Name).SequenceEqual(["", "Iteration 1", "Iteration 2"]),
                    $"groups {string.Join(",", grouped.Groups.Select(g => g.Name))}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Roadmap(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var start = await Field(f, p, "Start date", "date");
            var target = await Field(f, p, "Target date", "date");
            var a = await f.As(f.Frank, m => m.Send(Item(p, "Lộ trình")).AsTask());
            await Set(f, p, a.Id, start.Field.Id, new(null, null, new DateOnly(2026, 12, 7), null));
            await Set(f, p, a.Id, target.Field.Id, new(null, null, new DateOnly(2026, 12, 18), null));
            var view = await View(f, p, "Roadmap", "roadmap",
                new ViewConfig(StartField: start.Field.Id.ToString(), TargetField: target.Field.Id.ToString(), Zoom: "quarter"));
            var page = await Items(f, p, view);
            var wrong = await Throws<ValidationException>(() => View(f, p, "Sai", "roadmap", new ViewConfig(StartField: Guid.CreateVersion7().ToString())));
            var item = page.Groups.Single().Items.Single();
            return Expect(item.Start == new DateOnly(2026, 12, 7) && item.Target == new DateOnly(2026, 12, 18), $"dates {item.Start}..{item.Target}")
                ?? Expect(view.Config.Zoom == "quarter", $"zoom {view.Config.Zoom}")
                ?? Expect(wrong?.Metadata.ContainsKey("start_field") == true, "unknown start field accepted");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> BadFilter(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var empty = await Throws<ValidationException>(() => View(f, p, "A", "table", new ViewConfig(Filter: "is:open status:")));
            var quote = await Throws<ValidationException>(() => View(f, p, "B", "table", new ViewConfig(Filter: "label:\"bug")));
            var unknown = await Throws<ValidationException>(() => View(f, p, "C", "table", new ViewConfig(Filter: "bogus:x")));
            var only = (await f.As(f.Frank, m => m.Query(new ListProjectViewsQuery(p.Id)).AsTask())).Single();
            var last = await Throws<ConflictException>(() => f.As(f.Frank, m => m.Send(new DeleteProjectViewCommand(p.Id, only.Row.Id)).AsTask()));
            return Expect(Message(empty) == "Position 16: missing value after \"status:\"", $"empty value: {Message(empty)}")
                ?? Expect(Message(quote) == "Position 7: unclosed quote", $"quote: {Message(quote)}")
                ?? Expect(Message(unknown) == "Position 1: unknown field \"bogus\"", $"unknown: {Message(unknown)}")
                ?? Expect(last?.Reason == "TASKS_VIEW_LAST", "last view deleted");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static string? Message(ValidationException? e) => e?.Metadata.TryGetValue("filter", out var m) == true ? m : null;

    private static Task<ProjectView> View(RunsFixture f, ProjectDetailRow p, string name, string layout, ViewConfig? config) =>
        f.As(f.Frank, m => m.Send(new CreateProjectViewCommand(p.Id, name, layout, config)).AsTask());

    private static Task<ProjectItemsPage> Items(RunsFixture f, ProjectDetailRow p, ProjectView view) =>
        f.As(f.Frank, m => m.Query(new ListProjectItemsQuery(p.Id, view.Row.Id, 0)).AsTask());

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
        f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand("V" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant(), "Dự án view", "")).AsTask());

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p) =>
        await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());

    private static CreateTaskItemCommand Item(ProjectDetailRow p, string title) =>
        new(p.WorkspaceId, title, "", p.Id, null, null, null, null, null, null, null, []);

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
