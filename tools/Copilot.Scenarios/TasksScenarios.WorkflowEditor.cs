using Copilot.Cqrs;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Workflows;

namespace Copilot.Scenarios;

public static class TasksWorkflowEditorScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_workflow_reorder_statuses_persists", () => Reorder(f));
        yield return new("tasks_workflow_forbidden_transition_rejected", () => Forbidden(f));
        yield return new("tasks_workflow_rule_moves_item_on_trigger", () => Rule(f));
    }

    private static async Task<string?> Reorder(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var before = await SeedAsync(f, p);
            var item = await f.As(f.Frank, m => m.Send(Item(p, "Đổi tên")).AsTask());
            var reversed = before.Statuses.AsEnumerable().Reverse().Select(o => Input(o, o.Name == "Todo" ? "Ready" : o.Name)).ToList();
            await SaveAsync(f, p, reversed, [], []);
            var after = await f.As(f.Frank, m => m.Query(new GetProjectWorkflowDefinitionQuery(p.Id)).AsTask());
            var renamed = await f.As(f.Frank, m => m.Query(new GetTaskItemQuery(p.WorkspaceId, item.Id)).AsTask());
            var names = string.Join(",", after.Statuses.Select(s => s.Name));
            return Expect(names == "Done,In progress,Ready,Backlog", $"order after save: {names}")
                ?? Expect(after.Statuses.Select(s => s.Id).SequenceEqual(before.Statuses.Select(s => s.Id).Reverse()), "status ids changed on reorder")
                ?? Expect(item.Status == "Todo" && renamed.Status == "Ready", $"renamed status on the task: {item.Status} → {renamed.Status}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Forbidden(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var before = await SeedAsync(f, p);
            await SaveAsync(f, p, [.. before.Statuses.Select(o => Input(o, o.Name))], [new(0, 1), new(1, 2), new(2, 3)], []);
            var item = await f.As(f.Frank, m => m.Send(Item(p, "Chuyển")).AsTask());
            var field = before.StatusFieldId!.Value;
            var skipped = await Throws<ForbiddenException>(() => Move(f, p, item.Id, field, before.Statuses[3].Id));
            var allowed = await Move(f, p, item.Id, field, before.Statuses[2].Id);
            return Expect(skipped?.Reason == "TASKS_WORKFLOW_TRANSITION", $"Todo → Done: {skipped?.Reason ?? "allowed"}")
                ?? Expect(skipped?.Message.Contains("\"Todo\"", StringComparison.Ordinal) == true, $"message: {skipped?.Message}")
                ?? Expect(allowed.Status == "In progress", $"Todo → In progress: {allowed.Status}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Rule(RunsFixture f)
    {
        var p = await CreateAsync(f);
        try
        {
            var before = await SeedAsync(f, p);
            var saved = await SaveAsync(f, p, [.. before.Statuses.Select(o => Input(o, o.Name))], [],
                [new(WorkflowTriggers.ItemAdded, 2), new(WorkflowTriggers.ItemClosed, 0)]);
            var item = await f.As(f.Frank, m => m.Send(Item(p, "Tự chuyển")).AsTask());
            var reopened = await Move(f, p, item.Id, before.StatusFieldId!.Value, before.Statuses[3].Id);
            return Expect(saved.Rules.Count == 2, $"rules saved: {saved.Rules.Count}")
                ?? Expect(item.Status == "In progress", $"item_added → {item.Status}")
                ?? Expect(reopened.Status == "Backlog", $"item_closed → {reopened.Status}");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<WorkflowDefinition> SeedAsync(RunsFixture f, ProjectDetailRow p)
    {
        var status = await f.As(f.Frank, m => m.Send(new CreateProjectFieldCommand(p.Id, "Status", "status")).AsTask());
        await f.As(f.Frank, m => m.Send(new SetFieldOptionsCommand(p.Id, status.Field.Id,
        [
            new(null, "Backlog", "gray", "todo"), new(null, "Todo", "blue", "todo"), new(null, "In progress", "yellow", "in_progress"),
            new(null, "Done", "green", "done"),
        ])).AsTask());
        return await f.As(f.Frank, m => m.Query(new GetProjectWorkflowDefinitionQuery(p.Id)).AsTask());
    }

    private static Task<WorkflowDefinition> SaveAsync(RunsFixture f, ProjectDetailRow p, List<FieldOptionInput> statuses, List<WorkflowLink> links,
        List<WorkflowRule> rules) =>
        f.As(f.Frank, m => m.Send(new SaveProjectWorkflowDefinitionCommand(p.Id, statuses, links, rules, [])).AsTask());

    private static FieldOptionInput Input(FieldOptionRow o, string name) => new(o.Id, name, o.Color, o.Category);

    private static Task<ItemRow> Move(RunsFixture f, ProjectDetailRow p, Guid item, Guid field, Guid option) =>
        f.As(f.Frank, m => m.Send(new SetItemFieldValueCommand(p.Id, item, field, new(null, null, null, option))).AsTask());

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f) =>
        f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand("WF" + Guid.CreateVersion7().ToString("N")[^7..].ToUpperInvariant(), "Workflow editor", "")).AsTask());

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p) =>
        await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());

    private static CreateTaskItemCommand Item(ProjectDetailRow p, string title) =>
        new(p.WorkspaceId, title, "", p.Id, "Todo", null, null, null, null, null, null, []);

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
