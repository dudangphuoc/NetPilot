using System.Text.Json.Nodes;
using Copilot.Harness;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Insights;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Views;
using Copilot.Security;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tasks.Plugin;

public static class TaskTools
{
    public static readonly ToolPlugin Plugin = new("tasks", "Task của project",
        "List, read, create and update the tasks of this project, set board fields, comment, log work, read fields and insights.",
        ["task_*", "project_*"], ["task", "công việc", "issue", "board", "sprint", "iteration", "trạng thái", "bình luận",
            "worklog", "insights", "backlog", "project"]);

    private static Dictionary<string, object?> SideEffect => new() { [ToolMetadata.SideEffectKey] = true };

    public static AIFunction List(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, CancellationToken ct, string view = "", string status = "", int limit = 50, int page = 0) =>
            await runner.RunAsync(args, async (m, p) => TaskToolRunner.OptionalId(view, "view") is { } viewId
                ? TaskToolViews.Page(await m.Query(new ListProjectItemsQuery(p.Id, viewId, page), ct))
                : TaskToolViews.Items(await m.Query(new ListTaskItemsQuery(p.WorkspaceId, p.Id, TaskToolRunner.Optional(status), null, null,
                    Math.Clamp(limit, 1, 200)), ct)), ct),
        new AIFunctionFactoryOptions
        {
            Name = "task_list", SerializerOptions = TaskToolJson.Relaxed,
            Description = "List the tasks of this project: by a saved view (view id, with its filter, sort and grouping; page from 0) or by status name.",
        });

    public static AIFunction Get(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string id, CancellationToken ct) => await runner.RunAsync(args, async (m, p) =>
            TaskToolViews.Item(await m.Query(new GetTaskItemQuery(p.WorkspaceId, TaskToolRunner.Id(id, "id")), ct), true), ct),
        new AIFunctionFactoryOptions { Name = "task_get", SerializerOptions = TaskToolJson.Relaxed, Description = "Read one task of this project by id." });

    public static AIFunction Create(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string title, CancellationToken ct, string description = "", string status = "", string priority = "",
            string labels = "") => await runner.RunAsync(args, async (m, p) => TaskToolViews.Item(await m.Send(new CreateTaskItemCommand(p.WorkspaceId,
                title, description, p.Id, TaskToolRunner.Optional(status), null, null, TaskToolRunner.Optional(priority), null, null, null,
                TaskToolRunner.Labels(labels) ?? []), ct), true), ct),
        new AIFunctionFactoryOptions
        {
            Name = "task_create", SerializerOptions = TaskToolJson.Relaxed, AdditionalProperties = SideEffect,
            Description = "Create a task in this project. status is a Status option name (empty = first option); labels is comma-separated.",
        });

    public static AIFunction Update(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string id, CancellationToken ct, string title = "", string description = "", string status = "",
            string priority = "", string labels = "") => await runner.RunAsync(args, async (m, p) => TaskToolViews.Item(await m.Send(
                new UpdateTaskItemCommand(p.WorkspaceId, TaskToolRunner.Id(id, "id"), null, new TaskItemFields
                {
                    Title = TaskToolRunner.Optional(title), Description = string.IsNullOrEmpty(description) ? null : description,
                    Status = TaskToolRunner.Optional(status), Labels = TaskToolRunner.Labels(labels),
                    Priority = TaskToolRunner.Optional(priority) is { } pr ? new(pr) : null,
                }), ct), true), ct),
        new AIFunctionFactoryOptions
        {
            Name = "task_update", SerializerOptions = TaskToolJson.Relaxed, AdditionalProperties = SideEffect,
            Description = "Change a task of this project; empty arguments stay unchanged. labels (comma-separated) replaces the label list.",
        });

    public static AIFunction SetField(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string id, string field, string value, CancellationToken ct) => await runner.RunAsync(args, async (m, p) =>
        {
            var target = TaskToolFieldValues.Find(await m.Query(new ListProjectFieldsQuery(p.Id), ct), field);
            var row = await m.Send(new SetItemFieldValueCommand(p.Id, TaskToolRunner.Id(id, "id"), target.Field.Id,
                TaskToolFieldValues.Parse(target, value)), ct);
            return TaskToolViews.Item(row, false);
        }, ct),
        new AIFunctionFactoryOptions
        {
            Name = "task_set_field", SerializerOptions = TaskToolJson.Relaxed,
            Description = "Set a project field on a task: field is a name or id; value is an option name (Status, single select), an iteration id, "
                + "a number, a date yyyy-MM-dd or text; empty clears it.",
        });

    public static AIFunction Comment(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string id, string body, CancellationToken ct) => await runner.RunAsync(args, async (m, p) =>
            new JsonObject { ["comment_id"] = (await m.Send(new AddTaskCommentCommand(p.WorkspaceId, TaskToolRunner.Id(id, "id"), body), ct)).ToString() }, ct),
        new AIFunctionFactoryOptions { Name = "task_comment", SerializerOptions = TaskToolJson.Relaxed, Description = "Add a Markdown comment to a task." });

    public static AIFunction WorklogAdd(TaskToolRunner runner, IClock clock) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string id, int minutes, CancellationToken ct, string note = "") => await runner.RunAsync(args, async (m, p) =>
            new JsonObject
            {
                ["worklog_id"] = (await m.Send(new AddTaskWorklogCommand(p.WorkspaceId, TaskToolRunner.Id(id, "id"), minutes * 60,
                    clock.UtcNow.AddMinutes(-minutes), note), ct)).ToString(),
            }, ct),
        new AIFunctionFactoryOptions
        {
            Name = "task_worklog_add", SerializerOptions = TaskToolJson.Relaxed, AdditionalProperties = SideEffect,
            Description = "Log work time (minutes, ending now) on a task, with an optional note.",
        });

    public static AIFunction Fields(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, CancellationToken ct) => await runner.RunAsync(args, async (m, p) =>
            TaskToolViews.Fields(await m.Query(new ListProjectFieldsQuery(p.Id), ct)), ct),
        new AIFunctionFactoryOptions
        {
            Name = "project_fields", SerializerOptions = TaskToolJson.Relaxed,
            Description = "List the fields of this project (Status, Iteration, custom fields) with their options.",
        });

    public static AIFunction Insights(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, CancellationToken ct, string groupBy = "") => await runner.RunAsync(args, async (m, p) =>
            TaskToolViews.Insights(await m.Query(new GetProjectBreakdownQuery(p.Id, TaskToolRunner.Optional(groupBy)), ct),
                await m.Query(new GetProjectBurnupQuery(p.Id, null, null), ct)), ct),
        new AIFunctionFactoryOptions
        {
            Name = "project_insights", SerializerOptions = TaskToolJson.Relaxed,
            Description = "Project insights: task counts by status category grouped by a field name (or Assignees), and the recent burn-up.",
        });
}
