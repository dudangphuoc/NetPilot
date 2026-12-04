using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Tasks.Comments;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Views;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Tasks.Plugin;

public static class ProjectTaskTools
{
    public static readonly string[] Names = ["list_projects", "list_tasks", "get_task", "create_task", "update_task", "add_comment", "log_time", "link_pr",
        "pull_jira_issue", "delete_tasks"];

    public static readonly ToolPlugin Plugin = new("projects", "Project và task",
        "Work across the caller's task projects by project id or key: list projects and tasks, read a task with comments and pull requests, create, update, "
        + "comment, log time, link a pull request, pull a Jira issue and delete tasks.",
        Names, ["project", "projects", "dự án", "task", "công việc", "issue", "jira", "pull request"]);

    public static Dictionary<string, object?> SideEffect => new() { [ToolMetadata.SideEffectKey] = true };

    private const string ProjectArg = "project is a project id or key (from list_projects); it may be empty when the caller sees exactly one project.";

    private const string TaskArg = "task is a task id or key such as ABC-12.";

    public static AIFunction ListProjects(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, CancellationToken ct) =>
            await runner.RunUserAsync(args, async m => ProjectTaskViews.Projects(await m.Query(new ListTaskProjectsQuery(), ct)), ct),
        new AIFunctionFactoryOptions
        {
            Name = "list_projects", SerializerOptions = TaskToolJson.Relaxed,
            Description = "List the task projects the caller is a member of (within the API key's workspace): id, key, name, role, open items.",
        });

    public static AIFunction ListTasks(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, CancellationToken ct, string project = "", string status = "", string assignee = "", string iteration = "",
            string query = "", int page = 0) => await runner.RunProjectAsync(args, project, async (sp, m, p) =>
            {
                var views = await m.Query(new ListProjectViewsQuery(p.Id), ct);
                var view = views.FirstOrDefault(v => string.IsNullOrWhiteSpace(v.Config.Filter)) ?? views.FirstOrDefault()
                    ?? throw new PreconditionException("TASKS_VIEW_NOT_FOUND", "This project has no view");
                var me = string.Equals(assignee.Trim(), "me", StringComparison.OrdinalIgnoreCase);
                Guid[] people = me || string.IsNullOrWhiteSpace(assignee)
                    ? [] : [await ProjectTaskRefs.PersonAsync(m, p, sp.GetRequiredService<ICurrentUser>().RequireUser(), assignee, ct) ?? Guid.Empty];
                var current = string.Equals(iteration.Trim(), "current", StringComparison.OrdinalIgnoreCase);
                Guid[] iterations = current || string.IsNullOrWhiteSpace(iteration) ? [] : [await ProjectTaskRefs.IterationAsync(m, p, iteration, ct)];
                var quick = new ViewQuickFilter(query.Trim(), ProjectTaskRefs.List(status), people, me, [], [], iterations, current, [], null, null);
                return ProjectTaskViews.Page(await m.Query(new ListProjectItemsQuery(p.Id, view.Row.Id, Math.Max(page, 0), quick), ct));
            }, ct),
        new AIFunctionFactoryOptions
        {
            Name = "list_tasks", SerializerOptions = TaskToolJson.Relaxed,
            Description = "List tasks of a project, 200 per page (page from 0). Filters: status (comma-separated status names), assignee (me, a person id, email "
                + "or name), iteration (current, an iteration id or name), query (words in the title or key). " + ProjectArg,
        });

    public static AIFunction GetTask(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string task, CancellationToken ct, string project = "") => await runner.RunProjectAsync(args, project, async (sp, m, p) =>
        {
            var item = await ProjectTaskRefs.TaskAsync(m, p, task, ct);
            var comments = await m.Query(new ListTaskCommentsV2Query(p.WorkspaceId, item.Id, 100), ct);
            var prs = await sp.GetRequiredService<ITaskPrSource>().ListForItemAsync(p.WorkspaceId, item.Id, ct);
            return ProjectTaskViews.Detail(item, comments, prs);
        }, ct),
        new AIFunctionFactoryOptions
        {
            Name = "get_task", SerializerOptions = TaskToolJson.Relaxed,
            Description = "Read one task with its full description, comments and linked pull requests. " + TaskArg + " " + ProjectArg,
        });

    public static AIFunction CreateTask(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string title, CancellationToken ct, string project = "", string description = "", string status = "",
            string priority = "", string labels = "", string assignee = "", string iteration = "", string estimate_minutes = "") =>
            await runner.RunProjectAsync(args, project, async (sp, m, p) =>
            {
                var person = string.IsNullOrWhiteSpace(assignee) ? null
                    : await ProjectTaskRefs.PersonAsync(m, p, sp.GetRequiredService<ICurrentUser>().RequireUser(), assignee, ct);
                Guid? sprint = string.IsNullOrWhiteSpace(iteration) ? null : await ProjectTaskRefs.IterationAsync(m, p, iteration, ct);
                var estimate = string.IsNullOrWhiteSpace(estimate_minutes) ? null : ProjectTaskRefs.Minutes(estimate_minutes, "estimate_minutes") * 60;
                return ProjectTaskViews.Task(await m.Send(new CreateTaskItemCommand(p.WorkspaceId, title, description, p.Id, TaskToolRunner.Optional(status), null,
                    person, TaskToolRunner.Optional(priority), null, estimate, null, ProjectTaskRefs.List(labels), sprint), ct));
            }, ct),
        new AIFunctionFactoryOptions
        {
            Name = "create_task", SerializerOptions = TaskToolJson.Relaxed, AdditionalProperties = SideEffect,
            Description = "Create a task. status is a status name (empty = first status); labels comma-separated; assignee me, a person id, email or name; "
                + "iteration an iteration id or name; estimate_minutes whole minutes. " + ProjectArg,
        });

    public static AIFunction UpdateTask(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string task, CancellationToken ct, string project = "", string title = "", string description = "",
            string status = "", string assignee = "", string priority = "", string iteration = "", string estimate_minutes = "", string labels = "") =>
            await runner.RunProjectAsync(args, project, async (sp, m, p) =>
            {
                var item = await ProjectTaskRefs.TaskAsync(m, p, task, ct);
                var user = sp.GetRequiredService<ICurrentUser>().RequireUser();
                var fields = new TaskItemFields
                {
                    Title = TaskToolRunner.Optional(title), Description = string.IsNullOrEmpty(description) ? null : description,
                    Status = TaskToolRunner.Optional(status), Labels = TaskToolRunner.Labels(labels),
                    Priority = string.IsNullOrWhiteSpace(priority) ? null : new(ProjectTaskRefs.IsNone(priority) ? null : priority.Trim()),
                    AssigneePersonId = string.IsNullOrWhiteSpace(assignee) ? null
                        : new(ProjectTaskRefs.IsNone(assignee) ? null : await ProjectTaskRefs.PersonAsync(m, p, user, assignee, ct)),
                    SprintId = string.IsNullOrWhiteSpace(iteration) ? null
                        : new(ProjectTaskRefs.IsNone(iteration) ? null : await ProjectTaskRefs.IterationAsync(m, p, iteration, ct)),
                    EstimateSeconds = string.IsNullOrWhiteSpace(estimate_minutes) ? null
                        : new(ProjectTaskRefs.Minutes(estimate_minutes, "estimate_minutes") * 60),
                };
                return ProjectTaskViews.Task(await m.Send(new UpdateTaskItemCommand(p.WorkspaceId, item.Id, null, fields), ct));
            }, ct),
        new AIFunctionFactoryOptions
        {
            Name = "update_task", SerializerOptions = TaskToolJson.Relaxed, AdditionalProperties = SideEffect,
            Description = "Change a task; empty arguments stay unchanged, none clears assignee, priority, iteration or estimate_minutes. status is a status name; "
                + "labels (comma-separated) replaces the list; assignee me, a person id, email or name; iteration an id or name. " + TaskArg + " " + ProjectArg,
        });

    public static AIFunction AddComment(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string task, string body, CancellationToken ct, string project = "") =>
            await runner.RunProjectAsync(args, project, async (_, m, p) =>
            {
                var item = await ProjectTaskRefs.TaskAsync(m, p, task, ct);
                return new JsonObject { ["comment_id"] = (await m.Send(new AddTaskCommentCommand(p.WorkspaceId, item.Id, body), ct)).ToString(), ["task"] = item.Key };
            }, ct),
        new AIFunctionFactoryOptions
        {
            Name = "add_comment", SerializerOptions = TaskToolJson.Relaxed, AdditionalProperties = SideEffect,
            Description = "Add a Markdown comment to a task. " + TaskArg + " " + ProjectArg,
        });

    public static AIFunction LogTime(TaskToolRunner runner, IClock clock) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string task, int minutes, CancellationToken ct, string project = "", string note = "") =>
            await runner.RunProjectAsync(args, project, async (_, m, p) =>
            {
                var item = await ProjectTaskRefs.TaskAsync(m, p, task, ct);
                var id = await m.Send(new AddTaskWorklogCommand(p.WorkspaceId, item.Id, minutes * 60, clock.UtcNow.AddMinutes(-minutes), note), ct);
                return new JsonObject { ["worklog_id"] = id.ToString(), ["task"] = item.Key, ["minutes"] = minutes };
            }, ct),
        new AIFunctionFactoryOptions
        {
            Name = "log_time", SerializerOptions = TaskToolJson.Relaxed, AdditionalProperties = SideEffect,
            Description = "Log work time on a task: minutes ending now, with an optional note. " + TaskArg + " " + ProjectArg,
        });

    public static AIFunction DeleteTasks(TaskToolRunner runner) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string tasks, CancellationToken ct, string project = "") =>
            await runner.RunProjectAsync(args, project, async (_, m, p) =>
            {
                var refs = ProjectTaskRefs.List(tasks);
                if (refs.Length > DeleteTaskItemsCommandHandler.MaxIds) throw ProjectTaskRefs.Invalid("tasks", $"At most {DeleteTaskItemsCommandHandler.MaxIds} tasks");
                var ids = new List<Guid>(refs.Length);
                foreach (var t in refs) ids.Add(Guid.TryParse(t, out var id) ? id : (await ProjectTaskRefs.TaskAsync(m, p, t, ct)).Id);
                return new JsonObject { ["deleted"] = await m.Send(new DeleteTaskItemsCommand(p.Id, ids), ct) };
            }, ct),
        new AIFunctionFactoryOptions
        {
            Name = "delete_tasks", SerializerOptions = TaskToolJson.Relaxed, AdditionalProperties = SideEffect,
            Description = "Delete tasks of a project (soft delete; needs the write role). tasks is a comma-separated list of task ids or keys. " + ProjectArg,
        });
}
