using Copilot.Cqrs;
using Copilot.Modules.Identity.Workspaces;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksP11W1Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w1_owner_project_hidden_workspace", () => Owner(f));
        yield return new("tasks_p11w1_member_roles_read_then_write", () => Roles(f));
        yield return new("tasks_p11w1_workspace_role_grants_nothing", () => Outsiders(f));
        yield return new("tasks_p11w1_owner_rules_and_delete", () => OwnerRules(f));
    }

    private static async Task<string?> Owner(RunsFixture f)
    {
        var project = await CreateAsync(f, f.Frank);
        try
        {
            var me = await f.As(f.Frank, m => m.Query(new GetMeQuery()).AsTask());
            var listed = await f.As(f.Frank, m => m.Query(new ListTaskProjectsQuery()).AsTask());
            var members = await f.As(f.Frank, m => m.Query(new ListProjectMembersQuery(project.Id)).AsTask());
            var kind = await ScalarAsync<string>(f, "SELECT kind FROM iam.workspaces WHERE id = @id", project.WorkspaceId);
            var wsRole = await ScalarAsync<string>(f, "SELECT role FROM iam.members WHERE workspace_id = @id", project.WorkspaceId);
            var bad = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand("1x", "", null)).AsTask()));
            return Expect(project is { Role: "owner", Template: "none" } && project.CreatedBy == f.Frank, $"created: role {project.Role}, by {project.CreatedBy}")
                ?? Expect(kind == "project" && wsRole == "owner", $"hidden workspace kind {kind}, iam role {wsRole}")
                ?? Expect(me.Workspaces.All(w => w.WorkspaceId != project.WorkspaceId), "the hidden workspace is listed by GetMe")
                ?? Expect(listed.Any(p => p.Id == project.Id), "the owner does not see the project")
                ?? Expect(members is [{ Role: "owner" } o] && o.UserId == f.Frank, $"members: {string.Join(",", members.Select(x => x.Role))}")
                ?? Expect(bad?.Metadata.ContainsKey("key") == true && bad.Metadata.ContainsKey("name"), "invalid key and name accepted");
        }
        finally { await DeleteAsync(f, f.Frank, project.Id); }
    }

    private static async Task<string?> Roles(RunsFixture f)
    {
        var project = await CreateAsync(f, f.Frank);
        try
        {
            var item = await f.As(f.Frank, m => m.Send(Item(project, "Một")).AsTask());
            await f.As(f.Frank, m => m.Send(new SetProjectMemberCommand(project.Id, "erin@copilot.local", "read")).AsTask());
            var read = await f.As(f.Erin, m => m.Query(new GetTaskItemQuery(project.WorkspaceId, item.Id)).AsTask());
            var seen = await f.As(f.Erin, m => m.Query(new GetTaskProjectQuery(project.Id)).AsTask());
            var denied = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(Item(project, "Hai")).AsTask()));
            var invite = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new SetProjectMemberCommand(project.Id, "gina@copilot.local", "read")).AsTask()));
            var wsRead = await ScalarAsync<string>(f, $"SELECT role FROM iam.members WHERE workspace_id = @id AND user_id = '{f.Erin}'", project.WorkspaceId);
            await f.As(f.Frank, m => m.Send(new SetProjectMemberCommand(project.Id, "ERIN@copilot.local", "write")).AsTask());
            var written = await f.As(f.Erin, m => m.Send(Item(project, "Ba")).AsTask());
            var wsWrite = await ScalarAsync<string>(f, $"SELECT role FROM iam.members WHERE workspace_id = @id AND user_id = '{f.Erin}'", project.WorkspaceId);
            await f.As(f.Frank, m => m.Send(new RemoveProjectMemberCommand(project.Id, f.Erin)).AsTask());
            var gone = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Query(new GetTaskItemQuery(project.WorkspaceId, item.Id)).AsTask()));
            return Expect(read.Id == item.Id && seen.Role == "read" && wsRead == "viewer", $"read member: role {seen.Role}, iam {wsRead}")
                ?? Expect(denied?.Reason == "IAM_PERMISSION_DENIED", $"read member wrote: {denied?.Reason ?? "allowed"}")
                ?? Expect(invite?.Reason == "TASKS_PROJECT_ROLE", $"read member invited: {invite?.Reason ?? "allowed"}")
                ?? Expect(written.WorkspaceId == project.WorkspaceId && wsWrite == "developer", $"write member: iam {wsWrite}")
                ?? Expect(gone is not null, "a removed member still reads");
        }
        finally { await DeleteAsync(f, f.Frank, project.Id); }
    }

    private static async Task<string?> Outsiders(RunsFixture f)
    {
        var project = await CreateAsync(f, f.Frank);
        try
        {
            var item = await f.As(f.Frank, m => m.Send(Item(project, "Riêng")).AsTask());
            var get = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new GetTaskProjectQuery(project.Id)).AsTask()));
            var list = await f.As(f.Gina, m => m.Query(new ListTaskProjectsQuery()).AsTask());
            var items = await Throws<ForbiddenException>(() => f.As(f.Gina, m => m.Query(new GetTaskItemQuery(project.WorkspaceId, item.Id)).AsTask()));
            var admin = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new GetTaskItemQuery(project.WorkspaceId, item.Id)).AsTask(), true));
            var adminProject = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new GetTaskProjectQuery(project.Id)).AsTask(), true));
            var invite = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Send(new SetProjectMemberCommand(project.Id, "gina@copilot.local", "admin")).AsTask()));
            return Expect(get?.Reason == "TASKS_PROJECT_NOT_FOUND", $"workspace admin read the project: {get?.Reason ?? "allowed"}")
                ?? Expect(list.All(p => p.Id != project.Id), "workspace admin lists the project")
                ?? Expect(items?.Reason == "IAM_PERMISSION_DENIED", $"workspace admin read an item: {items?.Reason ?? "allowed"}")
                ?? Expect(admin?.Reason == "TASKS_PROJECT_NOT_FOUND" && adminProject is not null, $"instance admin read: {admin?.Reason ?? "allowed"}")
                ?? Expect(invite is not null, "an outsider invited themselves");
        }
        finally { await DeleteAsync(f, f.Frank, project.Id); }
    }

    private static async Task<string?> OwnerRules(RunsFixture f)
    {
        var project = await CreateAsync(f, f.Frank);
        await f.As(f.Frank, m => m.Send(new SetProjectMemberCommand(project.Id, "erin@copilot.local", "admin")).AsTask());
        var updated = await f.As(f.Erin, m => m.Send(new UpdateTaskProjectCommand(project.Id, "Đổi tên", "Mô tả ngắn", "# README", "acme", "web")).AsTask());
        var removeOwner = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new RemoveProjectMemberCommand(project.Id, f.Frank)).AsTask()));
        var adminDelete = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new DeleteTaskProjectCommand(project.Id)).AsTask()));
        var closed = await f.As(f.Erin, m => m.Send(new CloseTaskProjectCommand(project.Id)).AsTask());
        await f.As(f.Frank, m => m.Send(new TransferProjectOwnerCommand(project.Id, f.Erin)).AsTask());
        var roles = await f.As(f.Erin, m => m.Query(new ListProjectMembersQuery(project.Id)).AsTask());
        await DeleteAsync(f, f.Erin, project.Id);
        var after = await Throws<NotFoundException>(() => f.As(f.Erin, m => m.Query(new GetTaskProjectQuery(project.Id)).AsTask()));
        var deleted = await ScalarAsync<bool>(f, "SELECT deleted_at IS NOT NULL FROM iam.workspaces WHERE id = @id", project.WorkspaceId);
        return Expect(updated is { Name: "Đổi tên", ShortDescription: "Mô tả ngắn", Readme: "# README", DefaultRepoOwner: "acme", DefaultRepoName: "web" },
                $"update: {updated.Name} {updated.DefaultRepoOwner}/{updated.DefaultRepoName}")
            ?? Expect(removeOwner?.Reason == "TASKS_PROJECT_OWNER", $"owner removed: {removeOwner?.Reason ?? "allowed"}")
            ?? Expect(adminDelete?.Reason == "TASKS_PROJECT_ROLE", $"admin deleted: {adminDelete?.Reason ?? "allowed"}")
            ?? Expect(closed.ClosedAt is not null, "close did not set closed_at")
            ?? Expect(roles.Single(r => r.UserId == f.Erin).Role == "owner" && roles.Single(r => r.UserId == f.Frank).Role == "admin",
                $"transfer: {string.Join(",", roles.Select(r => r.Role))}")
            ?? Expect(after is not null && deleted, $"delete: still readable {after is null}, workspace deleted {deleted}");
    }

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f, Guid user) =>
        f.As(user, m => m.Send(new CreateTaskProjectCommand("P" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant(), "Dự án thử", "Ngắn")).AsTask());

    private static async Task DeleteAsync(RunsFixture f, Guid user, Guid project)
        => await f.As(user, m => m.Send(new DeleteTaskProjectCommand(project)).AsTask());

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
