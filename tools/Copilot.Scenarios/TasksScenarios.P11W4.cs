using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Workflows;

namespace Copilot.Scenarios;

public static class TasksP11W4Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w4_item_added_sets_todo", () => Added(f));
        yield return new("tasks_p11w4_item_closed_sets_done", () => Closed(f));
        yield return new("tasks_p11w4_disabled_does_nothing", () => Disabled(f));
        yield return new("tasks_p11w4_no_recursion", () => NoRecursion(f));
    }

    private static async Task<string?> Added(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var status = await StatusField(f, p);
            await Save(f, p, WorkflowTriggers.ItemAdded, status, "Todo", true);
            var item = await f.As(f.Frank, m => m.Send(Item(p, "Mới")).AsTask());
            var list = await f.As(f.Frank, m => m.Query(new ListProjectWorkflowsQuery(p.Id)).AsTask());
            return Expect(item.Status == "Todo", $"status {item.Status}") ?? Expect(list is [{ Trigger: "item_added", Enabled: true }], $"workflows {list.Count}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Closed(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var status = await StatusField(f, p);
            await Save(f, p, WorkflowTriggers.ItemClosed, status, "Done", true);
            var item = await f.As(f.Frank, m => m.Send(Item(p, "Đóng")).AsTask());
            var closed = await Set(f, p, item.Id, status, "Shipped");
            return Expect(closed.Status == "Done" && closed.StatusCategory == "done", $"status {closed.Status}/{closed.StatusCategory}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Disabled(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var status = await StatusField(f, p);
            await Save(f, p, WorkflowTriggers.ItemAdded, status, "In progress", false);
            await Save(f, p, WorkflowTriggers.ItemClosed, status, "Done", false);
            var item = await f.As(f.Frank, m => m.Send(Item(p, "Tắt")).AsTask());
            var closed = await Set(f, p, item.Id, status, "Shipped");
            return Expect(item.Status == "Backlog", $"added status {item.Status}") ?? Expect(closed.Status == "Shipped", $"closed status {closed.Status}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> NoRecursion(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var status = await StatusField(f, p);
            await Save(f, p, WorkflowTriggers.ItemAdded, status, "Done", true);
            await Save(f, p, WorkflowTriggers.ItemClosed, status, "In progress", true);
            await Save(f, p, WorkflowTriggers.ItemReopened, status, "Todo", true);
            var item = await f.As(f.Frank, m => m.Send(Item(p, "Vòng")).AsTask());
            var events = await f.As(f.Frank, m => m.Query(new ListTaskItemEventsQuery(p.WorkspaceId, item.Id, 100)).AsTask());
            var statusEvents = events.Count(e => e.Field == "status");
            return Expect(item.Status == "Done", $"status {item.Status}") ?? Expect(statusEvents == 2, $"status events {statusEvents}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task Save(RunsFixture f, ProjectDetailRow p, string trigger, ProjectFieldView status, string option, bool enabled) =>
        await f.As(f.Frank, m => m.Send(new SaveProjectWorkflowCommand(p.Id, trigger, status.Field.Id, Option(status, option), enabled)).AsTask());

    private static Task<ItemRow> Set(RunsFixture f, ProjectDetailRow p, Guid item, ProjectFieldView status, string option) =>
        f.As(f.Frank, m => m.Send(new SetItemFieldValueCommand(p.Id, item, status.Field.Id, new(null, null, null, Option(status, option)))).AsTask());

    private static Guid Option(ProjectFieldView status, string name) => status.Options.Single(o => o.Name == name).Id;

    private static async Task<ProjectFieldView> StatusField(RunsFixture f, ProjectDetailRow p)
    {
        var status = await f.As(f.Frank, m => m.Send(new CreateProjectFieldCommand(p.Id, "Status", "status")).AsTask());
        return await f.As(f.Frank, m => m.Send(new SetFieldOptionsCommand(p.Id, status.Field.Id,
        [
            new(null, "Backlog", "gray", "todo"), new(null, "Todo", "gray", "todo"), new(null, "In progress", "yellow", "in_progress"),
            new(null, "Shipped", "purple", "done"), new(null, "Done", "green", "done"),
        ])).AsTask());
    }

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f) =>
        f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand("W" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant(), "Dự án workflow", "")).AsTask());

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p) =>
        await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());

    private static CreateTaskItemCommand Item(ProjectDetailRow p, string title) =>
        new(p.WorkspaceId, title, "", p.Id, null, null, null, null, null, null, null, []);

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
