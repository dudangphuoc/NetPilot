using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Keys;
using Copilot.Modules.Identity.Mail;
using Copilot.Modules.Identity.Sessions;
using Copilot.Modules.Identity.Users;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Handover;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksP13W4Scenarios
{
    private const string Password = "mat-khau-p13w4-du-dai";
    private const string LeaverName = "Người nghỉ việc";

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p13w4_offboard_hands_over_and_keeps_history", () => Offboard(f));
        yield return new("tasks_p13w4_handover_skips_non_member", () => HandoverSkips(f));
        yield return new("tasks_p13w4_inactive_lists_never_signed_in", () => Inactive(f));
        yield return new("tasks_p13w4_orphaned_work_lists_leaver_items", () => Orphaned(f));
    }

    private static async Task<string?> Offboard(RunsFixture f)
    {
        var email = Email("leaver");
        var users = new List<Guid>();
        var p1 = await CreateAsync(f);
        var p2 = await CreateAsync(f);
        try
        {
            var (leaver, firstItem, keyToken) = await SetupLeaverAsync(f, email, users, p1, p2);
            var keyBefore = await AuthenticatesAsync(f, keyToken);
            var missing = await Throws<ConflictException>(() => f.As(f.Gina, m => m.Send(new OffboardUserCommand(leaver, null, new Dictionary<Guid, Guid>())).AsTask(), true));
            await f.As(f.Gina, m => m.Send(new OffboardUserCommand(leaver, f.Frank, new Dictionary<Guid, Guid>())).AsTask(), true);
            var keyAfter = await AuthenticatesAsync(f, keyToken);
            return Expect(missing?.Reason == "IAM_OFFBOARD_OWNER_REQUIRED" && missing.Message.Contains(p1.Key, StringComparison.Ordinal),
                       $"no receiver: {missing?.Reason ?? "offboarded"} {missing?.Message}")
                ?? Expect(keyBefore && !keyAfter, $"api key before {keyBefore}, after {keyAfter}")
                ?? await VerifyOffboardAsync(f, email, leaver, p1, firstItem);
        }
        finally
        {
            await DeleteProjectAsync(f, f.Frank, p1);
            await DeleteProjectAsync(f, f.Frank, p2);
            await DeleteUsersAsync(f, users);
        }
    }

    private static async Task<(Guid Leaver, Guid FirstItem, string KeyToken)> SetupLeaverAsync(RunsFixture f, string email, List<Guid> users,
        ProjectDetailRow p1, ProjectDetailRow p2)
    {
        var leaver = await ActiveUserAsync(f, email);
        users.Add(leaver);
        await ProjectJoin.AddMemberAsync(f, f.Frank, leaver, p1.Id, email, "admin");
        await f.As(f.Frank, m => m.Send(new TransferProjectOwnerCommand(p1.Id, leaver)).AsTask());
        await ProjectJoin.AddMemberAsync(f, f.Frank, leaver, p2.Id, email, "write");
        var person = Guid.CreateVersion7();
        await ExecAsync(f, $"INSERT INTO tasks.people (id, workspace_id, user_id, display_name, created_at, updated_at) VALUES ('{person}', '{p1.WorkspaceId}', @id, '{LeaverName}', now(), now())", leaver);
        var items = new List<Guid>();
        for (var i = 1; i <= 3; i++)
        {
            var title = $"Việc {i}";
            var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p1.WorkspaceId, title, "", p1.Id, null, null, null, null, null, null, null, [])).AsTask());
            await ExecAsync(f, $"UPDATE tasks.items SET assignee_person_id = '{person}' WHERE workspace_id = '{p1.WorkspaceId}' AND id = @id", item.Id);
            items.Add(item.Id);
        }
        await f.As(leaver, m => m.Send(new AddTaskCommentCommand(p1.WorkspaceId, items[0], "Ghi chú trước khi nghỉ")).AsTask());
        var key = await f.As(leaver, m => m.Send(new CreateApiKeyCommand("p13w4")).AsTask());
        await ExecAsync(f, "INSERT INTO tasks_github.user_tokens (user_id, login, tokens, key_version, updated_at) VALUES (@id, 'leaver', '\\x00'::bytea, 1, now())", leaver);
        return (leaver, items[0], key.Token);
    }

    private static async Task<string?> VerifyOffboardAsync(RunsFixture f, string email, Guid leaver, ProjectDetailRow p1, Guid firstItem)
    {
        var login = await Throws<ForbiddenException>(() => LoginAsync(f, email));
        var memberships = await ScalarAsync<long>(f, "SELECT count(*) FROM tasks.project_members WHERE user_id = @id", leaver);
        var owner = await ScalarAsync<string>(f, $"SELECT role FROM tasks.project_members WHERE project_id = '{p1.Id}' AND user_id = @id", f.Frank);
        var moved = await ScalarAsync<long>(f, $"""
            SELECT count(*) FROM tasks.items i JOIN tasks.people pe ON pe.workspace_id = i.workspace_id AND pe.id = i.assignee_person_id
            WHERE i.workspace_id = '{p1.WorkspaceId}' AND pe.user_id = @id
            """, f.Frank);
        var author = await ScalarAsync<string>(f, $"""
            SELECT pe.display_name FROM tasks.item_comments c JOIN tasks.people pe ON pe.workspace_id = c.workspace_id AND pe.id = c.author_person_id
            WHERE c.workspace_id = '{p1.WorkspaceId}' AND c.item_id = @id
            """, firstItem);
        var people = await f.As(f.Frank, m => m.Query(new ListOffboardedPeopleQuery()).AsTask());
        var tokens = await ScalarAsync<long>(f, "SELECT count(*) FROM tasks_github.user_tokens WHERE user_id = @id", leaver);
        return Expect(login?.Reason == "IAM_ACCOUNT_OFFBOARDED", $"leaver login: {login?.Reason ?? "signed in"}")
            ?? Expect(memberships == 0, $"leaver still in {memberships} projects")
            ?? Expect(owner == "owner", $"receiver role in P1: {owner}")
            ?? Expect(moved == 3, $"items moved to the receiver: {moved}")
            ?? Expect(author == LeaverName, $"old comment author: {author}")
            ?? Expect(people.Any(p => p.Id == leaver && p.Name == LeaverName), $"offboarded people: {string.Join(",", people.Select(p => p.Name))}")
            ?? Expect(tokens == 0, $"GitHub tokens left: {tokens}");
    }

    private static async Task<string?> HandoverSkips(RunsFixture f)
    {
        var project = await CreateAsync(f);
        try
        {
            await ProjectJoin.AddMemberAsync(f, f.Frank, f.Erin, project.Id, "erin@copilot.local", "write");
            var skipped = await f.As(f.Frank, m => m.Send(new HandoverUserWorkCommand(f.Erin, f.Gina, [project.Id], true, false)).AsTask());
            var done = await f.As(f.Frank, m => m.Send(new HandoverUserWorkCommand(f.Erin, f.Frank, [project.Id], true, false)).AsTask());
            var notAdmin = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new HandoverUserWorkCommand(f.Frank, f.Erin, [project.Id], true, false)).AsTask()));
            return Expect(skipped.Skipped.SequenceEqual([project.Id]) && skipped.Done.Count == 0, $"non-member receiver: done {skipped.Done.Count}, skipped {skipped.Skipped.Count}")
                ?? Expect(done.Done.SequenceEqual([project.Id]) && done.Skipped.Count == 0, $"member receiver: done {done.Done.Count}, skipped {done.Skipped.Count}")
                ?? Expect(notAdmin?.Reason == "TASKS_PROJECT_ROLE", $"write member handed over: {notAdmin?.Reason ?? "allowed"}");
        }
        finally { await DeleteProjectAsync(f, f.Frank, project); }
    }

    private static async Task<string?> Inactive(RunsFixture f)
    {
        var users = new List<Guid>();
        try
        {
            var fresh = await ActiveUserAsync(f, Email("idle"));
            users.Add(fresh);
            var list = await f.As(f.Gina, m => m.Query(new ListInactiveUsersQuery(0)).AsTask(), true);
            var byUser = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Query(new ListInactiveUsersQuery(0)).AsTask()));
            return Expect(list.Any(u => u.Id == fresh && u.LastSeenAt is null), $"never signed-in account missing from {list.Count} inactive")
                ?? Expect(byUser is not null, "a non-admin listed inactive users");
        }
        finally { await DeleteUsersAsync(f, users); }
    }

    private static async Task<string?> Orphaned(RunsFixture f)
    {
        var project = await CreateAsync(f);
        var leaver = Guid.CreateVersion7();
        var users = new List<Guid> { leaver };
        try
        {
            await ExecAsync(f, $"INSERT INTO iam.users (id, email, name, is_instance_admin, created_at, admin_dashboard, status) VALUES (@id, '{Email("gone")}', '{LeaverName}', false, now(), false, 'offboarded')", leaver);
            var person = Guid.CreateVersion7();
            await ExecAsync(f, $"INSERT INTO tasks.people (id, workspace_id, user_id, display_name, created_at, updated_at) VALUES ('{person}', '{project.WorkspaceId}', @id, '{LeaverName}', now(), now())", leaver);
            var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(project.WorkspaceId, "Việc treo", "", project.Id, null, null, null, null, null, null, null, [])).AsTask());
            await ExecAsync(f, $"UPDATE tasks.items SET assignee_person_id = '{person}' WHERE workspace_id = '{project.WorkspaceId}' AND id = @id", item.Id);
            var work = await f.As(f.Frank, m => m.Query(new ListOrphanedWorkQuery([project.Id])).AsTask());
            var stranger = await f.As(f.Erin, m => m.Query(new ListOrphanedWorkQuery([project.Id])).AsTask());
            return Expect(work.Any(w => w.Row is { Kind: "item" } && w.Row.RefId == item.Id && w.Row.UserId == leaver && w.UserName == LeaverName),
                       $"orphaned: {string.Join(",", work.Select(w => $"{w.Row.Kind}:{w.Row.Title}"))}")
                ?? Expect(stranger.Count == 0, $"non-admin saw {stranger.Count} orphaned rows");
        }
        finally
        {
            await DeleteProjectAsync(f, f.Frank, project);
            await DeleteUsersAsync(f, users);
        }
    }

    private static async Task<Guid> ActiveUserAsync(RunsFixture f, string email)
    {
        var signup = await InScopeTxAsync(f, Guid.Empty, sp => new RegisterCommandHandler(sp.GetRequiredService<IWriteSession>(), sp.GetRequiredService<IClock>(),
            new SignupPolicy(true), f.Get<MailOptions>(), sp.GetRequiredService<TokenService>(), sp.GetServices<IProjectInviteSignup>())
            .Handle(new RegisterCommand(email, LeaverName, Password), default).AsTask());
        await f.As(f.Gina, m => m.Send(new ApproveUserCommand(signup.UserId)).AsTask(), true);
        return signup.UserId;
    }

    private static async Task<bool> AuthenticatesAsync(RunsFixture f, string token)
    {
        await using var scope = f.Get<IServiceScopeFactory>().CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<RequestAuthenticator>().AuthenticateAsync(new RequestCredentials("Bearer " + token, null, true), default);
    }

    private static async Task<T> InScopeTxAsync<T>(RunsFixture f, Guid user, Func<IServiceProvider, Task<T>> body) => await f.InScope(user, async sp =>
    {
        var db = sp.GetRequiredService<IWriteSession>();
        await db.BeginAsync(default);
        try
        {
            var result = await body(sp);
            await db.CommitAsync(default);
            return result;
        }
        catch
        {
            await db.RollbackAsync(default);
            throw;
        }
    });

    private static Task<LoginOutcome> LoginAsync(RunsFixture f, string email) => f.Anonymous(m => m.Send(new LoginCommand(email, Password, "scenario")).AsTask());

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f) =>
        f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand("W" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant(), "Dự án bàn giao", "P13W4")).AsTask());

    private static async Task DeleteProjectAsync(RunsFixture f, Guid owner, ProjectDetailRow project)
    {
        await f.As(owner, m => m.Send(new DeleteTaskProjectCommand(project.Id)).AsTask());
        await ExecAsync(f, """
            DELETE FROM tasks.project_access_audit WHERE project_id = @id;
            DELETE FROM tasks.project_join_requests WHERE project_id = @id;
            DELETE FROM tasks.project_invites WHERE project_id = @id;
            """, project.Id);
    }

    private static async Task DeleteUsersAsync(RunsFixture f, List<Guid> users)
    {
        foreach (var id in users)
            await ExecAsync(f, """
                UPDATE tasks.people SET user_id = NULL WHERE user_id = @id;
                UPDATE tasks.item_comments SET author_user_id = NULL WHERE author_user_id = @id;
                DELETE FROM tasks.project_members WHERE user_id = @id;
                DELETE FROM tasks.project_access_audit WHERE actor_id = @id OR target_user_id = @id;
                DELETE FROM tasks.project_join_requests WHERE user_id = @id;
                DELETE FROM tasks_github.user_tokens WHERE user_id = @id;
                DELETE FROM iam.api_keys WHERE user_id = @id;
                DELETE FROM iam.sessions WHERE user_id = @id;
                DELETE FROM iam.mail_outbox WHERE to_address = (SELECT email FROM iam.users WHERE id = @id);
                WITH m AS (DELETE FROM iam.members WHERE user_id = @id RETURNING workspace_id, role)
                DELETE FROM iam.workspaces w USING m WHERE w.id = m.workspace_id AND m.role = 'owner' AND w.kind = 'standard';
                DELETE FROM iam.users WHERE id = @id;
                """, id);
    }

    private static string Email(string tag) => $"p13w4-{tag}-{Guid.CreateVersion7().ToString("N")[^8..]}@scenario.test";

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
