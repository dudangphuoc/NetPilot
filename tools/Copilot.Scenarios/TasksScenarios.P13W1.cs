using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Mail;
using Copilot.Modules.Identity.Sessions;
using Copilot.Modules.Identity.Users;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksP13W1Scenarios
{
    private const string Password = "mat-khau-p13w1-du-dai";

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p13w1_signup_waits_for_approval", () => Pending(f));
        yield return new("tasks_p13w1_invite_link_signup_when_signup_off", () => InviteSignup(f));
        yield return new("tasks_p13w1_invite_rules", () => InviteRules(f));
        yield return new("tasks_p13w1_invite_needs_name_and_email_and_mails_link", () => InviteFields(f));
        yield return new("tasks_p13w1_join_code_request_and_audit", () => JoinAndAudit(f));
    }

    private static async Task<string?> Pending(RunsFixture f)
    {
        var (email, other) = (Email("pending"), Email("rejected"));
        var users = new List<Guid>();
        try
        {
            var signup = await RegisterAsync(f, email, true, f.Get<MailOptions>(), null);
            users.Add(signup.UserId);
            var blocked = await Throws<ForbiddenException>(() => LoginAsync(f, email));
            var byUser = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new ApproveUserCommand(signup.UserId)).AsTask()));
            var pending = await f.As(f.Gina, m => m.Query(new ListPendingUsersQuery()).AsTask(), true);
            await f.As(f.Gina, m => m.Send(new ApproveUserCommand(signup.UserId)).AsTask(), true);
            var login = await LoginAsync(f, email);
            var personal = await ScalarAsync<long>(f, "SELECT count(*) FROM iam.members m JOIN iam.workspaces w ON w.id = m.workspace_id WHERE m.user_id = @id AND w.kind = 'standard' AND m.role = 'owner'", signup.UserId);
            var rejected = await RegisterAsync(f, other, true, f.Get<MailOptions>(), null);
            users.Add(rejected.UserId);
            await f.As(f.Gina, m => m.Send(new RejectUserCommand(rejected.UserId)).AsTask(), true);
            var gone = await ScalarAsync<long>(f, "SELECT count(*) FROM iam.users WHERE id = @id", rejected.UserId);
            var rejectActive = await Throws<ConflictException>(() => f.As(f.Gina, m => m.Send(new RejectUserCommand(signup.UserId)).AsTask(), true));
            return Expect(signup is { PendingApproval: true } && signup.WorkspaceId == Guid.Empty, $"sign-up: pending {signup.PendingApproval}, workspace {signup.WorkspaceId}")
                ?? Expect(blocked?.Reason == "IAM_PENDING_APPROVAL", $"pending login: {blocked?.Reason ?? "signed in"}")
                ?? Expect(byUser is not null && pending.Any(u => u.Id == signup.UserId && u.Status == "pending"), "pending list or non-admin approval")
                ?? Expect(login.Ok && personal == 1, $"approved login {login.Ok} {login.FailureReason}, personal workspaces {personal}")
                ?? Expect(gone == 0 && rejectActive?.Reason == "IAM_USER_NOT_PENDING", $"reject: rows {gone}, active {rejectActive?.Reason ?? "deleted"}");
        }
        finally { await DeleteUsersAsync(f, users); }
    }

    private static async Task<string?> InviteSignup(RunsFixture f)
    {
        var project = await CreateAsync(f);
        var email = Email("invited");
        var users = new List<Guid>();
        try
        {
            var invite = await f.As(f.Frank, m => m.Send(new InviteProjectMemberCommand(project.Id, "Người được mời", email, "")).AsTask());
            var token = ProjectJoin.Token(invite.Link);
            var preview = await f.Anonymous(m => m.Query(new GetProjectInvitePreviewQuery(token)).AsTask());
            var closed = await Throws<ForbiddenException>(() => f.Anonymous(m => m.Send(new RegisterCommand(Email("closed"), "Đóng", Password)).AsTask()));
            var mismatch = await Throws<ForbiddenException>(() => f.Anonymous(m => m.Send(new RegisterCommand(Email("other"), "Khác", Password, null, token)).AsTask()));
            var joined = await f.Anonymous(m => m.Send(new RegisterCommand(email, preview.Name, Password, null, token)).AsTask());
            users.Add(joined.UserId);
            var status = await ScalarAsync<string>(f, "SELECT status FROM iam.users WHERE id = @id", joined.UserId);
            var members = await f.As(f.Frank, m => m.Query(new ListProjectMembersQuery(project.Id)).AsTask());
            var iam = await ScalarAsync<string>(f, $"SELECT role FROM iam.members WHERE workspace_id = '{project.WorkspaceId}' AND user_id = @id", joined.UserId);
            var login = await LoginAsync(f, email);
            return Expect(invite.Link.StartsWith("/projects/invite/", StringComparison.Ordinal) && !invite.Mailed, $"link {invite.Link}, mailed {invite.Mailed}")
                ?? Expect(preview is { Name: "Người được mời", Role: "write" } && preview.Email == email, $"preview {preview.Name} {preview.Email} {preview.Role}")
                ?? Expect(closed?.Reason == "IAM_SIGNUP_DISABLED", $"plain sign-up with signup off: {closed?.Reason ?? "allowed"}")
                ?? Expect(mismatch?.Reason == "TASKS_INVITE_EMAIL_MISMATCH", $"other email with the link: {mismatch?.Reason ?? "allowed"}")
                ?? Expect(status == "active" && joined.WorkspaceId == project.WorkspaceId && !joined.PendingApproval, $"status {status}, workspace {joined.WorkspaceId}")
                ?? Expect(members.Any(x => x.UserId == joined.UserId && x.Role == "write") && iam == "developer", $"member role / iam {iam}")
                ?? Expect(login.Ok, $"invited login: {login.FailureReason}");
        }
        finally { await DeleteProjectAsync(f, f.Frank, project); await DeleteUsersAsync(f, users); }
    }

    private static async Task<string?> InviteRules(RunsFixture f)
    {
        var project = await CreateAsync(f);
        try
        {
            var stranger = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new SetProjectMemberCommand(project.Id, "gina@copilot.local", "read")).AsTask()));
            var forGina = await f.As(f.Frank, m => m.Send(new InviteProjectMemberCommand(project.Id, "Gina", "gina@copilot.local", "read")).AsTask());
            var mismatch = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new AcceptProjectInviteCommand(ProjectJoin.Token(forGina.Link))).AsTask()));
            await ExecAsync(f, "UPDATE tasks.project_invites SET expires_at = now() - interval '1 day' WHERE id = @id", forGina.InviteId);
            var expired = await Throws<ForbiddenException>(() => f.As(f.Gina, m => m.Send(new AcceptProjectInviteCommand(ProjectJoin.Token(forGina.Link))).AsTask()));
            await ProjectJoin.AddMemberAsync(f, f.Frank, f.Erin, project.Id, "erin@copilot.local", "admin");
            var owner = await Throws<ValidationException>(() => f.As(f.Erin, m => m.Send(new InviteProjectMemberCommand(project.Id, "Gina", "gina@copilot.local", "owner")).AsTask()));
            var removeOwner = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new RemoveProjectMemberCommand(project.Id, f.Frank)).AsTask()));
            var notMember = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new GetTaskProjectQuery(project.Id)).AsTask()));
            return Expect(stranger?.Reason == "TASKS_PROJECT_INVITE_REQUIRED", $"SetProjectMember on a stranger: {stranger?.Reason ?? "added"}")
                ?? Expect(mismatch?.Reason == "TASKS_INVITE_EMAIL_MISMATCH", $"other account accepted: {mismatch?.Reason ?? "joined"}")
                ?? Expect(expired?.Reason == "TASKS_INVITE_EXPIRED", $"expired invite: {expired?.Reason ?? "joined"}")
                ?? Expect(owner?.Metadata.ContainsKey("role") == true, "an admin invited an owner")
                ?? Expect(removeOwner?.Reason == "TASKS_PROJECT_OWNER", $"owner removed: {removeOwner?.Reason ?? "removed"}")
                ?? Expect(notMember?.Reason == "TASKS_PROJECT_NOT_FOUND", $"stranger read the project: {notMember?.Reason ?? "allowed"}");
        }
        finally { await DeleteProjectAsync(f, f.Frank, project); }
    }

    private static async Task<string?> InviteFields(RunsFixture f)
    {
        var project = await CreateAsync(f);
        var email = Email("mailed");
        try
        {
            var noName = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new InviteProjectMemberCommand(project.Id, "  ", email, "write")).AsTask()));
            var badEmails = new List<bool>();
            foreach (var bad in new[] { "abc", "a@b", "a b@c.d" })
            {
                var e = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new InviteProjectMemberCommand(project.Id, "Tên", bad, "write")).AsTask()));
                badEmails.Add(e?.Metadata.ContainsKey("email") == true);
            }
            var mailOn = new MailOptions("smtp.scenario.invalid", 587, "", "", "Copilot <copilot@scenario.test>", "https://copilot.scenario.test", false);
            var sent = await InScopeTxAsync(f, f.Frank, sp => new InviteProjectMemberCommandHandler(sp.GetRequiredService<IWriteSession>(),
                sp.GetRequiredService<Copilot.Modules.Identity.Access.ICurrentUser>(), sp.GetRequiredService<IClock>(), mailOn, sp.GetRequiredService<ProjectAccess>())
                .Handle(new InviteProjectMemberCommand(project.Id, "Người nhận thư", email, "read"), default).AsTask());
            var mails = await ScalarAsync<long>(f, $"SELECT count(*) FROM iam.mail_outbox WHERE kind = 'project_invite' AND text_body LIKE '%https://copilot.scenario.test/projects/invite/%' AND to_address = '{email}' AND @id IS NOT NULL", sent.InviteId);
            return Expect(noName?.Metadata.ContainsKey("name") == true, "an invite without a name was accepted")
                ?? Expect(badEmails is [true, true, true], $"bad emails rejected: {string.Join(",", badEmails)}")
                ?? Expect(sent.Mailed && mails == 1, $"mailed {sent.Mailed}, outbox rows {mails}");
        }
        finally
        {
            await ExecAsync(f, $"DELETE FROM iam.mail_outbox WHERE to_address = '{email}' AND @id IS NOT NULL", project.Id);
            await DeleteProjectAsync(f, f.Frank, project);
        }
    }

    private static async Task<string?> JoinAndAudit(RunsFixture f)
    {
        var project = await CreateAsync(f);
        var owner = f.Frank;
        try
        {
            var before = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new GetJoinTargetQuery("ABCDEFGHIJKLMNOP")).AsTask()));
            var code = await f.As(f.Frank, m => m.Send(new RotateProjectJoinCodeCommand(project.Id, true)).AsTask());
            var target = await f.As(f.Gina, m => m.Query(new GetJoinTargetQuery(code.ToLowerInvariant())).AsTask());
            var request = await f.As(f.Gina, m => m.Send(new RequestProjectJoinCommand(code, "write", "Cho mình vào")).AsTask());
            var early = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new GetTaskProjectQuery(project.Id)).AsTask()));
            var decided = await f.As(f.Frank, m => m.Send(new DecideProjectJoinRequestCommand(request, true, "read")).AsTask());
            var joined = await f.As(f.Gina, m => m.Query(new GetTaskProjectQuery(project.Id)).AsTask());
            await MembershipChurnAsync(f, project, code);
            owner = f.Erin;
            await f.As(f.Erin, m => m.Send(new RotateProjectJoinCodeCommand(project.Id, false)).AsTask());
            var off = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new GetJoinTargetQuery(code)).AsTask()));
            var audit = await f.As(f.Erin, m => m.Query(new ListProjectAccessAuditQuery(project.Id, 50)).AsTask());
            string[] expected = ["request_created", "request_approved", "invite_created", "invite_accepted", "role_changed", "member_removed", "request_created",
                "request_cancelled", "request_created", "request_rejected", "invite_created", "invite_revoked", "owner_transferred"];
            var actions = audit.Select(a => a.Row.Action).Reverse().ToArray();
            return Expect(before is not null && target.ProjectKey == project.Key && code.Length == 16, $"join target: code {code}, key {target.ProjectKey}")
                ?? Expect(early?.Reason == "TASKS_PROJECT_NOT_FOUND", $"requester read before approval: {early?.Reason ?? "allowed"}")
                ?? Expect(decided.Request is { State: "approved", Role: "read" } && joined.Role == "read", $"approved as {decided.Request.Role}, member {joined.Role}")
                ?? Expect(off is not null, "a cleared join code still resolves")
                ?? Expect(actions.SequenceEqual(expected), $"audit: {string.Join(",", actions)}");
        }
        finally { await DeleteProjectAsync(f, owner, project); }
    }

    private static async Task MembershipChurnAsync(RunsFixture f, ProjectDetailRow project, string code)
    {
        await ProjectJoin.AddMemberAsync(f, f.Frank, f.Erin, project.Id, "erin@copilot.local", "write");
        await f.As(f.Frank, m => m.Send(new SetProjectMemberCommand(project.Id, "erin@copilot.local", "admin")).AsTask());
        await f.As(f.Frank, m => m.Send(new RemoveProjectMemberCommand(project.Id, f.Gina)).AsTask());
        var again = await f.As(f.Gina, m => m.Send(new RequestProjectJoinCommand(code, "read", "")).AsTask());
        await f.As(f.Gina, m => m.Send(new CancelMyJoinRequestCommand(again)).AsTask());
        var third = await f.As(f.Gina, m => m.Send(new RequestProjectJoinCommand(code, "read", "")).AsTask());
        await f.As(f.Frank, m => m.Send(new DecideProjectJoinRequestCommand(third, false, "")).AsTask());
        var spare = await f.As(f.Frank, m => m.Send(new InviteProjectMemberCommand(project.Id, "Dự phòng", Email("spare"), "read")).AsTask());
        await f.As(f.Frank, m => m.Send(new RevokeProjectInviteCommand(project.Id, spare.InviteId)).AsTask());
        await f.As(f.Frank, m => m.Send(new TransferProjectOwnerCommand(project.Id, f.Erin)).AsTask());
    }

    private static Task<RegisterResult> RegisterAsync(RunsFixture f, string email, bool signupOn, MailOptions mail, string? token) =>
        InScopeTxAsync(f, Guid.Empty, sp => new RegisterCommandHandler(sp.GetRequiredService<IWriteSession>(), sp.GetRequiredService<IClock>(), new SignupPolicy(signupOn),
            mail, sp.GetRequiredService<TokenService>(), sp.GetServices<IProjectInviteSignup>()).Handle(new RegisterCommand(email, "Người mới", Password, null, token), default).AsTask());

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
        f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand("Q" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant(), "Dự án mời", "P13W1")).AsTask());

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
                DELETE FROM iam.sessions WHERE user_id = @id;
                DELETE FROM iam.mail_outbox WHERE to_address = (SELECT email FROM iam.users WHERE id = @id);
                WITH m AS (DELETE FROM iam.members WHERE user_id = @id RETURNING workspace_id, role)
                DELETE FROM iam.workspaces w USING m WHERE w.id = m.workspace_id AND m.role = 'owner' AND w.kind = 'standard';
                DELETE FROM iam.users WHERE id = @id;
                """, id);
    }

    private static string Email(string tag) => $"p13w1-{tag}-{Guid.CreateVersion7().ToString("N")[^8..]}@scenario.test";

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
