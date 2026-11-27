using Copilot.Cqrs;
using Copilot.Modules.Identity.Keys;
using Copilot.Modules.Identity.RoleMatrixAdmin;
using Copilot.Modules.Identity.Invites;
using Copilot.Modules.Identity.Sessions;
using Copilot.Modules.Identity.Users;
using Copilot.Modules.Identity.Workspaces;
using Npgsql;

namespace Copilot.Scenarios;

/// <summary>P1 1.2 identity scenarios on a real PostgreSQL (scratch database, migrations from db/).</summary>
public static partial class IdentityScenarios
{
    public static IEnumerable<Scenario> All(ScratchDatabase db)
    {
        var f = new IdentityFixture(db);
        var s = new IdentityState();
        yield return new("db_migrations_applied", () => Task.FromResult(db.Applied == 32 ? null : $"applied {db.Applied}"));
        yield return new("bootstrap_creates_admin_workspace_key", () => Bootstrap(f, s));
        yield return new("token_stored_only_as_hash", () => TokenHashed(db, s));
        yield return new("anonymous_call_is_unauthenticated", () => Anonymous(f));
        yield return new("get_me_lists_owned_workspace", () => GetMe(f, s));
        yield return new("signup_user_chat_only_until_admin_allows", () => SignupChatOnly(f, s));
        yield return new("admin_user_crud_with_guards", () => UserCrud(f, s));
        yield return new("workspaces_main_subdomains_and_admin", () => WorkspaceAdmin(f, s));
        yield return new("invites_join_workspace_and_owner_rules", () => Invites(f, s));
        yield return new("role_matrix_editable_by_instance_admin", () => Matrix(f, s));
        yield return new("viewer_cannot_manage_embed_keys", () => ViewerForbidden(f, s));
        yield return new("non_member_is_forbidden", () => NonMember(f, s));
        yield return new("workspace_scoped_key_stays_in_workspace", () => ScopedKey(f, s));
        yield return new("revoked_key_stops_working", () => RevokedKey(f, s));
        yield return new("embed_key_validation", () => EmbedValidation(f, s));
        yield return new("internal_command_needs_system", () => InternalOnly(f, s));
        yield return new("failed_command_rolls_back", () => Rollback(f, db, s));
        foreach (var scenario in SessionScenarios(f, db)) yield return scenario;
        foreach (var scenario in EmailScenarios(f, new IdentityFixture(db, mail: true), db, s)) yield return scenario;
    }

    private static async Task<string?> Bootstrap(IdentityFixture f, IdentityState s)
    {
        var r = await f.AsSystem(m => m.Send(new BootstrapInstanceCommand("admin@copilot.local", "Quản trị", "main", "Main")).AsTask());
        (s.AdminId, s.WorkspaceId, s.OwnerKey) = (r.UserId, r.WorkspaceId, r.ApiKey);
        var again = await Throws<ConflictException>(() => f.AsSystem(m => m.Send(new BootstrapInstanceCommand("b@c.d", "B", "other", "O")).AsTask()));
        return Expect(r.ApiKey.StartsWith("cpk_", StringComparison.Ordinal) && r.ApiKey.Length == 44, "key format")
            ?? Expect(await f.Authenticates("Bearer " + r.ApiKey), "key does not authenticate")
            ?? Expect(again?.Reason == "IAM_ALREADY_BOOTSTRAPPED", $"second bootstrap: {again?.Reason}");
    }

    private static async Task<string?> TokenHashed(ScratchDatabase db, IdentityState s)
    {
        await using var conn = new NpgsqlConnection(db.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT count(*) FILTER (WHERE token_hash = @t OR position(@t in token_hash) > 0), max(hint) FROM iam.api_keys", conn);
        cmd.Parameters.AddWithValue("t", s.OwnerKey);
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return Expect(r.GetInt64(0) == 0, "plaintext token found") ?? Expect(r.GetString(1).StartsWith("cpk_", StringComparison.Ordinal), "hint missing");
    }

    private static async Task<string?> Anonymous(IdentityFixture f)
    {
        var e = await Throws<UnauthenticatedException>(() => f.AsBearer(null, m => m.Query(new GetMeQuery()).AsTask()));
        var bad = await Throws<UnauthenticatedException>(() => f.AsBearer("Bearer cpk_" + new string('0', 40), m => m.Query(new GetMeQuery()).AsTask()));
        return Expect(e?.Reason == "IAM_UNAUTHENTICATED", "anonymous allowed") ?? Expect(bad is not null, "unknown key allowed");
    }

    private static async Task<string?> GetMe(IdentityFixture f, IdentityState s)
    {
        var me = await f.AsBearer("Bearer " + s.OwnerKey, m => m.Query(new GetMeQuery()).AsTask());
        return Expect(me.User.IsInstanceAdmin && me.User.Name == "Quản trị", "user")
            ?? Expect(me.Workspaces.Single() is { Slug: "main", Role: "owner" }, "membership");
    }

    /// <summary>Self sign-up users start without Admin Dashboard; only instance admins list users and let them
    /// in.</summary>
    private static async Task<string?> SignupChatOnly(IdentityFixture f, IdentityState s)
    {
        var joined = await f.Anonymous(m => m.Send(new RegisterCommand("signup@scenario.test", "Người mới", "mat-khau-du-dai-123")).AsTask());
        var key = "Bearer " + await f.IssueKeyAsync("signup@scenario.test");
        var before = await f.AsBearer(key, m => m.Query(new GetMeQuery()).AsTask());
        var listByUser = await Throws<ForbiddenException>(() => f.AsBearer(key, m => m.Query(new ListUsersQuery()).AsTask()));
        var selfGrant = await Throws<ForbiddenException>(() => f.AsBearer(key, m => m.Send(new SetUserAdminDashboardCommand(joined.UserId, true)).AsTask()));
        var users = await f.AsBearer("Bearer " + s.OwnerKey, m => m.Query(new ListUsersQuery()).AsTask());
        await f.AsBearer("Bearer " + s.OwnerKey, m => m.Send(new SetUserAdminDashboardCommand(joined.UserId, true)).AsTask());
        var after = await f.AsBearer(key, m => m.Query(new GetMeQuery()).AsTask());
        return Expect(!before.User.AdminDashboard, "sign-up user may open Admin Dashboard")
            ?? Expect(listByUser is not null && selfGrant is not null, "a non-admin listed users or let themselves in")
            ?? Expect(users.Any(u => u.Id == joined.UserId && !u.AdminDashboard) && users.Any(u => u.IsInstanceAdmin && u.AdminDashboard), $"user list: {users.Count}")
            ?? Expect(after.User.AdminDashboard, "admin grant not applied");
    }

    /// <summary>Instance admins create, edit, disable / enable, reset the password of and delete users; they cannot
    /// disable or delete themselves; non-admins cannot do any of it.</summary>
    private static async Task<string?> UserCrud(IdentityFixture f, IdentityState s)
    {
        var admin = "Bearer " + s.OwnerKey;
        var id = await f.AsBearer(admin, m => m.Send(new CreateUserCommand("crud@scenario.test", "Crud", "mat-khau-ban-dau-1", false, true)).AsTask());
        await f.AsBearer(admin, m => m.Send(new UpdateUserCommand(id, "Crud Mới", "crud2@scenario.test", false, false)).AsTask());
        var edited = (await f.AsBearer(admin, m => m.Query(new GetUserDetailQuery(id)).AsTask())).User;
        var key = "Bearer " + await f.IssueKeyAsync("crud2@scenario.test");
        var byUser = await Throws<ForbiddenException>(() => f.AsBearer(key, m => m.Send(new SetUserDisabledCommand(s.AdminId, true)).AsTask()));
        await f.AsBearer(admin, m => m.Send(new SetUserDisabledCommand(id, true)).AsTask());
        var keyAfterDisable = await f.Authenticates(key);
        await f.AsBearer(admin, m => m.Send(new SetUserDisabledCommand(id, false)).AsTask());
        await f.AsBearer(admin, m => m.Send(new ResetUserPasswordCommand(id, "mat-khau-moi-12345")).AsTask());
        var selfDisable = await Throws<ForbiddenException>(() => f.AsBearer(admin, m => m.Send(new SetUserDisabledCommand(s.AdminId, true)).AsTask()));
        var selfDelete = await Throws<ForbiddenException>(() => f.AsBearer(admin, m => m.Send(new DeleteUserCommand(s.AdminId)).AsTask()));
        await f.AsBearer(admin, m => m.Send(new DeleteUserCommand(id)).AsTask());
        var gone = await Throws<NotFoundException>(() => f.AsBearer(admin, m => m.Query(new GetUserDetailQuery(id)).AsTask()));
        return Expect(edited is { Name: "Crud Mới", Email: "crud2@scenario.test", AdminDashboard: false }, $"edit: {edited.Name} {edited.Email}")
            ?? Expect(byUser is not null, "a non-admin disabled someone")
            ?? Expect(!keyAfterDisable, "API key still works after disable")
            ?? Expect(selfDisable?.Reason == "IAM_SELF_CHANGE" && selfDelete?.Reason == "IAM_SELF_CHANGE", "admin locked themself out")
            ?? Expect(gone is not null, "deleted user still there");
    }

    /// <summary>C-40: sub-domain → workspace slug ("main" for the bare domain and reserved names); admins list
    /// workspaces, rename one, cannot take a reserved slug, cannot rename or delete main.</summary>
    private static async Task<string?> WorkspaceAdmin(IdentityFixture f, IdentityState s)
    {
        var hosts = new WorkspaceHosts("copilot.example.vn");
        var admin = "Bearer " + s.OwnerKey;
        var ws = await f.AsBearer(admin, m => m.Send(new CreateWorkspaceCommand("sales", "Bán hàng")).AsTask());
        await f.AsBearer(admin, m => m.Send(new UpdateWorkspaceCommand(ws, "sales-vn", "Bán hàng VN")).AsTask());
        var reserved = await Throws<ValidationException>(() => f.AsBearer(admin, m => m.Send(new UpdateWorkspaceCommand(ws, "admin", "x")).AsTask()));
        var list = await f.AsBearer(admin, m => m.Query(new ListWorkspacesAdminQuery()).AsTask());
        var main = list.Single(w => w.Slug == WorkspaceHosts.Main);
        var renameMain = await Throws<ForbiddenException>(() => f.AsBearer(admin, m => m.Send(new UpdateWorkspaceCommand(main.Id, "other", "Main")).AsTask()));
        var deleteMain = await Throws<ForbiddenException>(() => f.AsBearer(admin, m => m.Send(new DeleteWorkspaceCommand(main.Id)).AsTask()));
        await f.AsBearer(admin, m => m.Send(new DeleteWorkspaceCommand(ws)).AsTask());
        var after = await f.AsBearer(admin, m => m.Query(new ListWorkspacesAdminQuery()).AsTask());
        return Expect(hosts.SlugFor("copilot.example.vn") == "main" && hosts.SlugFor("sales-vn.copilot.example.vn:443") == "sales-vn"
                && hosts.SlugFor("admin.copilot.example.vn") == "main" && hosts.SlugFor("localhost:5175") == "main"
                && hosts.UrlFor("main") == "https://copilot.example.vn" && hosts.UrlFor("x") == "https://x.copilot.example.vn", "host → slug")
            ?? Expect(list.Any(w => w is { Slug: "sales-vn", Name: "Bán hàng VN" }) && list[0].Slug == "main", "list / rename")
            ?? Expect(reserved is not null, "reserved slug accepted")
            ?? Expect(renameMain?.Reason == "IAM_MAIN_WORKSPACE" && deleteMain?.Reason == "IAM_MAIN_WORKSPACE", "main changed")
            ?? Expect(after.All(w => w.Id != ws), "deleted workspace still listed");
    }

    /// <summary>C-42: an invite code puts a sign-up (no personal workspace) or a signed-in user into the workspace with its
    /// role; a revoked code fails; admins cannot give the owner role; the last owner stays.</summary>
    private static async Task<string?> Invites(IdentityFixture f, IdentityState s)
    {
        var owner = "Bearer " + s.OwnerKey;
        var code = await f.AsBearer(owner, m => m.Send(new CreateInviteCommand(s.WorkspaceId, "member")).AsTask());
        var info = await f.Anonymous(m => m.Query(new GetInviteQuery(code.ToLowerInvariant())).AsTask());
        var joined = await f.Anonymous(m => m.Send(new RegisterCommand("invited@scenario.test", "Mời", "mat-khau-moi-du-dai-1", code)).AsTask());
        var invitedKey = "Bearer " + await f.IssueKeyAsync("invited@scenario.test");
        var me = await f.AsBearer(invitedKey, m => m.Query(new GetMeQuery()).AsTask());
        var admin = await KeyFor(f, s, "ws-admin@scenario.test", "admin");
        var adminCode = await f.AsBearer("Bearer " + admin, m => m.Send(new CreateInviteCommand(s.WorkspaceId, "developer", 0, 1)).AsTask());
        var ownerByAdmin = await Throws<ForbiddenException>(() => f.AsBearer("Bearer " + admin, m => m.Send(new CreateInviteCommand(s.WorkspaceId, "owner")).AsTask()));
        var other = await KeyFor(f, s, "joiner@scenario.test", null);
        await f.AsBearer("Bearer " + other, m => m.Send(new AcceptInviteCommand(adminCode)).AsTask());
        var usedUp = await Throws<NotFoundException>(() => f.Anonymous(m => m.Query(new GetInviteQuery(adminCode)).AsTask()));
        await f.AsBearer(owner, m => m.Send(new RevokeInviteCommand(s.WorkspaceId, code)).AsTask());
        var revoked = await Throws<NotFoundException>(() => f.Anonymous(m => m.Query(new GetInviteQuery(code)).AsTask()));
        var lastOwner = await Throws<ConflictException>(() => f.AsBearer(owner, m => m.Send(new SetMemberRoleCommand(s.WorkspaceId, "admin@copilot.local", "admin")).AsTask()));
        var joiner = await f.AsBearer("Bearer " + other, m => m.Query(new GetMeQuery()).AsTask());
        return Expect(info.WorkspaceId == s.WorkspaceId && info.Role == "member", "invite lookup")
            ?? Expect(joined.WorkspaceId == s.WorkspaceId && me.Workspaces.Count == 1 && me.Workspaces[0].Role == "member", $"sign-up with code: {me.Workspaces.Count} workspaces")
            ?? Expect(ownerByAdmin?.Reason == "IAM_OWNER_ONLY", "admin invited an owner")
            ?? Expect(joiner.Workspaces.Any(w => w.WorkspaceId == s.WorkspaceId && w.Role == "developer") && usedUp is not null, "accept / max uses")
            ?? Expect(revoked is not null, "revoked code still works")
            ?? Expect(lastOwner?.Reason == "IAM_LAST_OWNER", "last owner demoted");
    }

    /// <summary>C-42: instance admins change what a role grants (applied after commit), add and delete roles; others
    /// cannot.</summary>
    private static async Task<string?> Matrix(IdentityFixture f, IdentityState s)
    {
        var owner = "Bearer " + s.OwnerKey;
        var member = await KeyFor(f, s, "matrix-member@scenario.test", "member");
        var before = (await f.AsBearer("Bearer " + member, m => m.Query(new GetMeQuery()).AsTask())).Permissions["member"];
        var denied = await Throws<ForbiddenException>(() => f.AsBearer("Bearer " + member, m => m.Send(new SetRolePermissionCommand("member", "usage.read", true)).AsTask()));
        await f.AsBearer(owner, m => m.Send(new SetRolePermissionCommand("member", "usage.read", true)).AsTask());
        var after = await f.AsBearer(owner, m => m.Query(new GetRoleMatrixQuery()).AsTask());
        await f.AsBearer(owner, m => m.Send(new SetRolePermissionCommand("member", "usage.read", false)).AsTask());
        var ownerFixed = await Throws<ForbiddenException>(() => f.AsBearer(owner, m => m.Send(new SetRolePermissionCommand("owner", "usage.read", false)).AsTask()));
        await f.AsBearer(owner, m => m.Send(new CreateRoleCommand("analyst", "Analyst", "member")).AsTask());
        var withRole = await f.AsBearer(owner, m => m.Query(new GetRoleMatrixQuery()).AsTask());
        await f.AsBearer(owner, m => m.Send(new DeleteRoleCommand("analyst")).AsTask());
        var builtin = await Throws<ConflictException>(() => f.AsBearer(owner, m => m.Send(new DeleteRoleCommand("member")).AsTask()));
        return Expect(before.SequenceEqual(["workspace.read"]), $"member grants: {string.Join(',', before)}")
            ?? Expect(denied is not null, "a member edited the matrix")
            ?? Expect(after.Grants["member"].Contains("usage.read"), "grant not applied")
            ?? Expect(ownerFixed?.Reason == "IAM_OWNER_FIXED", "owner role edited")
            ?? Expect(withRole.Roles.Any(r => r.Name == "analyst") && withRole.Grants["analyst"].Contains("workspace.read"), "custom role")
            ?? Expect(builtin?.Reason == "IAM_ROLE_IN_USE", "built-in role deleted");
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }
}
