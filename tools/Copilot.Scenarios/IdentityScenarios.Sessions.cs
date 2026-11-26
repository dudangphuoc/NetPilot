using Copilot.Cqrs;
using Copilot.Modules.Identity.Sessions;
using Copilot.Modules.Identity.Workspaces;
using Npgsql;

namespace Copilot.Scenarios;

public static partial class IdentityScenarios
{
    private const string Password = "mat-khau-dung-123";

    private static IEnumerable<Scenario> SessionScenarios(IdentityFixture f, ScratchDatabase db)
    {
        yield return new("login_rejects_wrong_password_and_unknown_email", () => LoginRejects(f));
        yield return new("login_session_authenticates", () => LoginWorks(f));
        yield return new("session_cookie_ignored_cross_origin", () => CrossOrigin(f));
        yield return new("logout_revokes_session", () => Logout(f));
        yield return new("profile_update_and_devices", () => ProfileAndDevices(f));
        yield return new("lockout_after_five_failures_survives_rollback", () => Lockout(f));
        yield return new("change_password_signs_out_other_sessions", () => ChangePassword(f));
        yield return new("expired_and_idle_sessions_rejected", () => Expired(f, db));
        yield return new("weak_password_rejected", () => WeakPassword(f));
    }

    private static async Task<string> UserWithPassword(IdentityFixture f, string email)
    {
        await f.AsSystem(m => m.Send(new CreateUserCommand(email, email, Password)).AsTask());
        return email;
    }

    private static Task<LoginOutcome> Login(IdentityFixture f, string email, string password) =>
        f.Anonymous(m => m.Send(new LoginCommand(email, password, "scenario")).AsTask());

    private static async Task<string?> LoginRejects(IdentityFixture f)
    {
        var email = await UserWithPassword(f, "login1@copilot.local");
        var wrong = await Login(f, email, "sai-mat-khau-000");
        var unknown = await Login(f, "nobody@copilot.local", Password);
        return Expect(!wrong.Ok && wrong.FailureReason == "IAM_INVALID_CREDENTIALS", "wrong password accepted")
            ?? Expect(!unknown.Ok && unknown.FailureReason == "IAM_INVALID_CREDENTIALS", "unknown email gives a different answer");
    }

    private static async Task<string?> LoginWorks(IdentityFixture f)
    {
        var email = await UserWithPassword(f, "login2@copilot.local");
        var ok = await Login(f, email, Password);
        if (!ok.Ok || ok.Token is null) return $"login failed {ok.FailureReason}";
        var me = await f.AsSession(ok.Token, true, async (m, u) => (await m.Query(new GetMeQuery()), u.SessionId));
        return Expect(ok.Token.StartsWith("cps_", StringComparison.Ordinal), "token prefix")
            ?? Expect(me.Item1.User.Email == email && me.SessionId is not null, "session principal");
    }

    private static async Task<string?> CrossOrigin(IdentityFixture f)
    {
        var ok = await Login(f, await UserWithPassword(f, "login3@copilot.local"), Password);
        var e = await Throws<UnauthenticatedException>(() => f.AsSession(ok.Token, false, (m, _) => m.Query(new GetMeQuery()).AsTask()));
        return Expect(e is not null, "cookie accepted from another origin");
    }

    private static async Task<string?> Logout(IdentityFixture f)
    {
        var ok = await Login(f, await UserWithPassword(f, "login4@copilot.local"), Password);
        var revoked = await f.AsSession(ok.Token, true, (m, _) => m.Send(new LogoutCommand()).AsTask());
        var after = await Throws<UnauthenticatedException>(() => f.AsSession(ok.Token, true, (m, _) => m.Query(new GetMeQuery()).AsTask()));
        return Expect(revoked, "logout did not revoke") ?? Expect(after is not null, "session still valid after logout");
    }

    private static async Task<string?> Lockout(IdentityFixture f)
    {
        var email = await UserWithPassword(f, "login5@copilot.local");
        for (var i = 0; i < 5; i++) await Login(f, email, "sai-mat-khau-" + i);
        var locked = await Login(f, email, Password);
        await f.AsSystem(m => m.Send(new SetUserPasswordCommand(email, Password)).AsTask());
        var unlocked = await Login(f, email, Password);
        return Expect(!locked.Ok && locked.FailureReason == "IAM_ACCOUNT_LOCKED", $"not locked: {locked.FailureReason ?? "login ok"}")
            ?? Expect(unlocked.Ok, "admin reset did not unlock");
    }

    private static async Task<string?> ChangePassword(IdentityFixture f)
    {
        var email = await UserWithPassword(f, "login6@copilot.local");
        var a = await Login(f, email, Password);
        var b = await Login(f, email, Password);
        var signedOut = await f.AsSession(a.Token, true, (m, _) => m.Send(new ChangePasswordCommand(Password, "mat-khau-moi-456")).AsTask());
        var bAfter = await Throws<UnauthenticatedException>(() => f.AsSession(b.Token, true, (m, _) => m.Query(new GetMeQuery()).AsTask()));
        var aAfter = await f.AsSession(a.Token, true, (m, _) => m.Query(new GetMeQuery()).AsTask());
        var oldPassword = await Login(f, email, Password);
        return Expect(signedOut == 1, $"signed out {signedOut}") ?? Expect(bAfter is not null, "other session survived")
            ?? Expect(aAfter.User.Email == email, "current session lost") ?? Expect(!oldPassword.Ok, "old password still works");
    }

    private static async Task<string?> Expired(IdentityFixture f, ScratchDatabase db)
    {
        var email = await UserWithPassword(f, "login7@copilot.local");
        var absolute = await Login(f, email, Password);
        var idle = await Login(f, email, Password);
        await ExecAsync(db, "UPDATE iam.sessions SET expires_at = now() - interval '1 minute' WHERE user_agent = 'scenario' AND user_id = (SELECT id FROM iam.users WHERE email = 'login7@copilot.local') AND created_at = (SELECT min(created_at) FROM iam.sessions WHERE user_id = (SELECT id FROM iam.users WHERE email = 'login7@copilot.local'))");
        await ExecAsync(db, "UPDATE iam.sessions SET last_seen_at = now() - interval '13 hours' WHERE expires_at > now() AND user_id = (SELECT id FROM iam.users WHERE email = 'login7@copilot.local')");
        var e1 = await Throws<UnauthenticatedException>(() => f.AsSession(absolute.Token, true, (m, _) => m.Query(new GetMeQuery()).AsTask()));
        var e2 = await Throws<UnauthenticatedException>(() => f.AsSession(idle.Token, true, (m, _) => m.Query(new GetMeQuery()).AsTask()));
        return Expect(e1 is not null, "expired session accepted") ?? Expect(e2 is not null, "idle session accepted");
    }

    private static async Task<string?> WeakPassword(IdentityFixture f)
    {
        var e = await Throws<ValidationException>(() => f.AsSystem(m => m.Send(new CreateUserCommand("weak@copilot.local", "W", "ngan")).AsTask()));
        return Expect(e?.Metadata.ContainsKey("initial_password") == true, "weak password accepted");
    }

    private static async Task ExecAsync(ScratchDatabase db, string sql)
    {
        await using var conn = new NpgsqlConnection(db.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<string?> ProfileAndDevices(IdentityFixture f)
    {
        var email = await UserWithPassword(f, "profile@copilot.local");
        var a = await Login(f, email, Password);
        var b = await Login(f, email, Password);
        await f.AsSession(a.Token, true, (m, _) => m.Send(new Copilot.Modules.Identity.Profile.UpdateProfileCommand("Lan Anh", "en", "Asia/Ho_Chi_Minh",
            "Kế toán trưởng", "Luôn trả lời bằng bảng", null)).AsTask());
        var me = await f.AsSession(a.Token, true, (m, _) => m.Query(new GetMeQuery()).AsTask());
        var bad = await Throws<ValidationException>(() => f.AsSession(a.Token, true, (m, _) => m.Send(new Copilot.Modules.Identity.Profile.UpdateProfileCommand(
            "", "fr", "Mars/Olympus", "", "", null)).AsTask()));
        var devices = await f.AsSession(a.Token, true, (m, _) => m.Query(new Copilot.Modules.Identity.Profile.ListMySessionsQuery()).AsTask());
        var other = devices.Sessions.First(s => s.Id != devices.Current);
        await f.AsSession(a.Token, true, (m, _) => m.Send(new Copilot.Modules.Identity.Profile.RevokeMySessionCommand(other.Id)).AsTask());
        var gone = await Throws<UnauthenticatedException>(() => f.AsSession(b.Token, true, (m, _) => m.Query(new GetMeQuery()).AsTask()));
        return Expect(me.User is { Name: "Lan Anh", Language: "en", JobTitle: "Kế toán trưởng", Instructions: "Luôn trả lời bằng bảng" }, "profile not saved")
            ?? Expect(bad is not null && bad.Metadata.Count == 3, $"validation errors: {bad?.Metadata.Count}")
            ?? Expect(devices.Sessions.Count == 2 && devices.Current is not null, $"devices {devices.Sessions.Count}")
            ?? Expect(gone is not null, "revoked device still signed in");
    }
}
