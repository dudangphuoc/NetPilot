using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Sprints;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksW10SprintsScenarios
{
    private static readonly DateOnly Start = new(2026, 12, 1);
    private static readonly DateOnly End = new(2026, 12, 14);

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_w10_sprint_create_assign_list_backlog", () => AssignFlow(f));
        yield return new("tasks_w10_sprint_rules_and_close", () => Rules(f));
        yield return new("tasks_w10_sprint_outsider_and_other_workspace_blocked", () => Isolation(f));
        yield return new("tasks_w10_sprint_dropped_when_task_leaves_project", () => ProjectMove(f));
    }

    private static async Task<string?> AssignFlow(RunsFixture f)
    {
        var (ws, _, _) = await SeedAsync(f, TaskFeatures.Core, TaskFeatures.History);
        var sprint = await f.As(f.Frank, m => m.Send(new CreateTaskSprintCommand(ws, null, " Sprint 1 ", Start, End, "active")).AsTask());
        var t1 = await CreateAsync(f, ws, "Một", null);
        var t2 = await CreateAsync(f, ws, "Hai", sprint.Id);
        var t3 = await CreateAsync(f, ws, "Ba", null);
        var moved = await SetSprintAsync(f, f.Frank, ws, t1, sprint.Id);
        var inSprint = await ListAsync(f, ws, sprint.Id, false);
        var backlog = await ListAsync(f, ws, null, true);
        await SetSprintAsync(f, f.Frank, ws, t2, null);
        var backlogAfter = await ListAsync(f, ws, null, true);
        var events = await f.As(f.Frank, m => m.Query(new ListTaskItemEventsQuery(ws, t1.Id, 50)).AsTask());
        var timeline = await ScalarAsync(f, "SELECT count(*) FROM tasks_history.entries WHERE workspace_id = @ws AND item_id = @id AND kind = 'task.sprint_changed'",
            ws, t1.Id);
        var sprintEvent = events.SingleOrDefault(e => e.Field == "sprint_id");
        return Expect(sprint is { Name: "Sprint 1", State: "active", ProjectId: null, ClosedAt: null }, $"sprint: '{sprint.Name}' {sprint.State}")
            ?? Expect(t2.SprintId == sprint.Id && moved.SprintId == sprint.Id && moved.Version == 2, $"assigned: t2={t2.SprintId} t1={moved.SprintId} v{moved.Version}")
            ?? Expect(Ids(inSprint).SetEquals([t1.Id, t2.Id]), $"sprint list: {string.Join(",", inSprint.Select(i => i.Key))}")
            ?? Expect(Ids(backlog).SetEquals([t3.Id]), $"backlog: {string.Join(",", backlog.Select(i => i.Key))}")
            ?? Expect(Ids(backlogAfter).SetEquals([t2.Id, t3.Id]), $"backlog after unassign: {string.Join(",", backlogAfter.Select(i => i.Key))}")
            ?? Expect(sprintEvent is { Old: null } && sprintEvent.New?.Contains(sprint.Id.ToString(), StringComparison.Ordinal) == true,
                $"sprint_id event: {sprintEvent?.Old} -> {sprintEvent?.New}")
            ?? Expect(timeline == 1, $"task.sprint_changed timeline entries: {timeline}");
    }

    private static async Task<string?> Rules(RunsFixture f)
    {
        var (ws, _, project) = await SeedAsync(f, TaskFeatures.Core);
        var badDates = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new CreateTaskSprintCommand(ws, null, "x", End, Start, null)).AsTask()));
        var badState = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new CreateTaskSprintCommand(ws, null, "x", Start, End, "closed")).AsTask()));
        var projectSprint = await f.As(f.Frank, m => m.Send(new CreateTaskSprintCommand(ws, project, "Dự án", Start, End, null)).AsTask());
        var item = await CreateAsync(f, ws, "Không dự án", null);
        var wrongProject = await Throws<ValidationException>(() => SetSprintAsync(f, f.Frank, ws, item, projectSprint.Id));
        var s = await f.As(f.Frank, m => m.Send(new CreateTaskSprintCommand(ws, null, "S", Start, End, null)).AsTask());
        var edited = await f.As(f.Frank, m => m.Send(new UpdateTaskSprintCommand(ws, s.Id, "S đổi", Start, End.AddDays(7), "active")).AsTask());
        var closed = await f.As(f.Frank, m => m.Send(new CloseTaskSprintCommand(ws, s.Id)).AsTask());
        var toClosed = await Throws<ValidationException>(() => SetSprintAsync(f, f.Frank, ws, item, s.Id));
        var editClosed = await Throws<ConflictException>(() => f.As(f.Frank, m => m.Send(new UpdateTaskSprintCommand(ws, s.Id, "x", Start, End, "active")).AsTask()));
        var closeTwice = await Throws<ConflictException>(() => f.As(f.Frank, m => m.Send(new CloseTaskSprintCommand(ws, s.Id)).AsTask()));
        var open = await f.As(f.Frank, m => m.Query(new ListTaskSprintsQuery(ws, null, false)).AsTask());
        var all = await f.As(f.Frank, m => m.Query(new ListTaskSprintsQuery(ws, null, true)).AsTask());
        return Expect(badDates is not null && badState is not null, $"invalid sprint accepted: dates={badDates is null} state={badState is null}")
            ?? Expect(wrongProject?.Metadata.ContainsKey("sprint_id") == true, "task without project joined a project sprint")
            ?? Expect(edited is { Name: "S đổi", State: "active" } && edited.EndsOn == End.AddDays(7), $"edited: {edited.Name} {edited.State} {edited.EndsOn}")
            ?? Expect(closed is { State: "closed", ClosedAt: not null }, $"closed: {closed.State}")
            ?? Expect(toClosed is not null, "task joined a closed sprint")
            ?? Expect(editClosed?.Reason == "TASKS_SPRINT_CLOSED" && closeTwice?.Reason == "TASKS_SPRINT_CLOSED",
                $"closed sprint changed: {editClosed?.Reason ?? "edited"}, {closeTwice?.Reason ?? "closed again"}")
            ?? Expect(open.All(x => x.Id != s.Id) && all.Any(x => x.Id == s.Id) && all.Count == 2, $"lists: open {open.Count}, all {all.Count}");
    }

    private static async Task<string?> Isolation(RunsFixture f)
    {
        var (ws, outsider, _) = await SeedAsync(f, TaskFeatures.Core);
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Core, true, "")).AsTask());
        var sprint = await f.As(f.Gina, m => m.Send(new CreateTaskSprintCommand(ws, null, "Riêng", Start, End, "active")).AsTask());
        var item = await CreateAsync(f, ws, "Riêng", sprint.Id);
        var outList = await Throws<ForbiddenException>(() => f.As(outsider, m => m.Query(new ListTaskSprintsQuery(ws, null, true)).AsTask()));
        var outCreate = await Throws<ForbiddenException>(() => f.As(outsider, m => m.Send(new CreateTaskSprintCommand(ws, null, "x", Start, End, null)).AsTask()));
        var outAssign = await Throws<ForbiddenException>(() => SetSprintAsync(f, outsider, ws, item, null));
        var otherSprints = await f.As(f.Gina, m => m.Query(new ListTaskSprintsQuery(f.Workspace, null, true)).AsTask());
        var otherItems = await f.As(f.Gina, m => m.Query(new ListTaskItemsQuery(f.Workspace, null, null, null, null, 200, sprint.Id)).AsTask());
        var otherEdit = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Send(new UpdateTaskSprintCommand(f.Workspace, sprint.Id, "x", Start, End, "active")).AsTask()));
        var otherClose = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Send(new CloseTaskSprintCommand(f.Workspace, sprint.Id)).AsTask()));
        var foreignItem = await f.As(f.Gina, m => m.Send(new CreateTaskItemCommand(f.Workspace, "Ngoài", "", null, null, null, null, null, null, null, null, [])).AsTask());
        var crossAssign = await Throws<ValidationException>(() => SetSprintAsync(f, f.Gina, f.Workspace, foreignItem, sprint.Id));
        var after = await f.As(f.Gina, m => m.Query(new GetTaskItemQuery(ws, item.Id)).AsTask());
        return Expect(new[] { outList?.Reason, outCreate?.Reason, outAssign?.Reason }.All(r => r == "IAM_PERMISSION_DENIED"),
                $"outsider: {outList?.Reason ?? "listed"}, {outCreate?.Reason ?? "created"}, {outAssign?.Reason ?? "assigned"}")
            ?? Expect(otherSprints.All(x => x.Id != sprint.Id) && otherItems.Count == 0, $"other workspace sees {otherSprints.Count} sprints, {otherItems.Count} items")
            ?? Expect(otherEdit?.Reason == "TASKS_SPRINT_NOT_FOUND" && otherClose?.Reason == "TASKS_SPRINT_NOT_FOUND",
                $"other workspace changed the sprint: {otherEdit?.Reason ?? "edited"}, {otherClose?.Reason ?? "closed"}")
            ?? Expect(crossAssign is not null, "a task of another workspace joined the sprint")
            ?? Expect(after.SprintId == sprint.Id, $"sprint of the task after the attempts: {after.SprintId}");
    }

    private static async Task<string?> ProjectMove(RunsFixture f)
    {
        var (ws, _, project) = await SeedAsync(f, TaskFeatures.Core);
        var projectSprint = await f.As(f.Frank, m => m.Send(new CreateTaskSprintCommand(ws, project, "Dự án", Start, End, "active")).AsTask());
        var shared = await f.As(f.Frank, m => m.Send(new CreateTaskSprintCommand(ws, null, "Chung", Start, End, "active")).AsTask());
        var a = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(ws, "A", "", project, null, null, null, null, null, null, null, [], projectSprint.Id)).AsTask());
        var b = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(ws, "B", "", project, null, null, null, null, null, null, null, [], shared.Id)).AsTask());
        var movedA = await MoveProjectAsync(f, ws, a, null);
        var movedB = await MoveProjectAsync(f, ws, b, null);
        var smuggle = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(ws, movedA.Id, null,
            new TaskItemFields { SprintId = new(projectSprint.Id), ProjectId = new(null) })).AsTask()));
        return Expect(movedA.SprintId is null, $"task kept the sprint of its old project: {movedA.SprintId}")
            ?? Expect(movedB.SprintId == shared.Id, $"workspace-wide sprint dropped on project change: {movedB.SprintId}")
            ?? Expect(smuggle is not null, "project sprint assigned to a task outside the project");
    }

    private static Task<ItemRow> MoveProjectAsync(RunsFixture f, Guid ws, ItemRow item, Guid? project) =>
        f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(ws, item.Id, null, new TaskItemFields { ProjectId = new(project) })).AsTask());

    private static Task<ItemRow> CreateAsync(RunsFixture f, Guid ws, string title, Guid? sprint) =>
        f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(ws, title, "", null, null, null, null, null, null, null, null, [], sprint)).AsTask());

    private static Task<ItemRow> SetSprintAsync(RunsFixture f, Guid user, Guid ws, ItemRow item, Guid? sprint) =>
        f.As(user, m => m.Send(new UpdateTaskItemCommand(ws, item.Id, null, new TaskItemFields { SprintId = new(sprint) })).AsTask());

    private static Task<List<ItemRow>> ListAsync(RunsFixture f, Guid ws, Guid? sprint, bool backlog) =>
        f.As(f.Frank, m => m.Query(new ListTaskItemsQuery(ws, null, null, null, null, 200, sprint, backlog)).AsTask());

    private static HashSet<Guid> Ids(List<ItemRow> rows) => [.. rows.Select(r => r.Id)];

    private static async Task<(Guid Workspace, Guid Outsider, Guid Project)> SeedAsync(RunsFixture f, params string[] features)
    {
        var (ws, outsider, project) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        await using (var conn = new NpgsqlConnection(f.Connection))
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(SeedSql, conn);
            foreach (var (name, value) in new[] { ("ws", ws), ("outsider", outsider), ("project", project), ("gina", f.Gina), ("frank", f.Frank) })
                cmd.Parameters.AddWithValue(name, value);
            cmd.Parameters.AddWithValue("tag", ws.ToString("N")[^8..]);
            await cmd.ExecuteNonQueryAsync();
        }
        f.Get<RoleMatrix>().Invalidate();
        foreach (var feature in features) await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(ws, feature, true, "")).AsTask());
        return (ws, outsider, project);
    }

    private const string SeedSql = """
        INSERT INTO iam.users (id, email, name, is_instance_admin, created_at) VALUES (@outsider, 'otto-' || @tag || '@copilot.local', 'Otto', false, now());
        INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@ws, 'sprints-' || @tag, 'Sprints', now());
        INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@ws, @gina, 'admin', now()), (@ws, @frank, 'member', now());
        INSERT INTO tasks.projects (id, workspace_id, key, name, created_at, updated_at) VALUES (@project, @ws, 'SPR', 'Sprint project', now(), now());
        """;

    private static async Task<long> ScalarAsync(RunsFixture f, string sql, Guid ws, Guid id)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("ws", ws);
        cmd.Parameters.AddWithValue("id", id);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
