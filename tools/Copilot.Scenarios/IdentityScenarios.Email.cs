using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Modules.Identity.Email;
using Copilot.Modules.Identity.Invites;
using Copilot.Modules.Identity.Sessions;
using Copilot.Modules.Identity.Users;
using Copilot.Modules.Identity.Workspaces;
using Npgsql;

namespace Copilot.Scenarios;

public static partial class IdentityScenarios
{
    private static IEnumerable<Scenario> EmailScenarios(IdentityFixture off, IdentityFixture on, ScratchDatabase db, IdentityState s)
    {
        yield return new("signup_mails_verification_and_blocks_login", () => VerifySignup(on, db));
        yield return new("verification_resend_is_throttled_and_silent", () => ResendThrottled(on, db));
        yield return new("password_reset_link_works_once", () => PasswordReset(on, db));
        yield return new("invite_mailed_to_address", () => InviteMail(on, db, s));
        yield return new("mail_flows_refused_when_mail_off", () => MailOff(off));
    }

    private static async Task<string?> VerifySignup(IdentityFixture f, ScratchDatabase db)
    {
        const string email = "verify1@scenario.test";
        var created = await f.Anonymous(m => m.Send(new RegisterCommand(email, "Xác minh", Password)).AsTask());
        await f.AsSystem(m => m.Send(new ApproveUserCommand(created.UserId)).AsTask());
        var token = Link(await Mails(db, email, "verify"), "verify");
        var blocked = await Login(f, email, Password);
        var wrong = await Login(f, email, "sai-mat-khau-000");
        await f.Anonymous(m => m.Send(new VerifyEmailCommand(token)).AsTask());
        var ok = await Login(f, email, Password);
        var reuse = await Throws<ForbiddenException>(() => f.Anonymous(m => m.Send(new VerifyEmailCommand(token)).AsTask()));
        return Expect(created.VerificationRequired && token.StartsWith("cpv_", StringComparison.Ordinal), "no verification mail")
            ?? Expect(blocked.FailureReason == "IAM_EMAIL_UNVERIFIED", $"unverified login: {blocked.FailureReason}")
            ?? Expect(wrong.FailureReason == "IAM_INVALID_CREDENTIALS", "wrong password reveals the account state")
            ?? Expect(ok.Ok, "verified user cannot sign in") ?? Expect(reuse?.Reason == "IAM_TOKEN_INVALID", "link worked twice");
    }

    private static async Task<string?> ResendThrottled(IdentityFixture f, ScratchDatabase db)
    {
        const string email = "verify2@scenario.test";
        await f.Anonymous(m => m.Send(new RegisterCommand(email, "Gửi lại", Password)).AsTask());
        await f.Anonymous(m => m.Send(new ResendVerificationCommand(email)).AsTask());
        await f.Anonymous(m => m.Send(new ResendVerificationCommand("nobody-here@scenario.test")).AsTask());
        return Expect((await Mails(db, email, "verify")).Count == 1, "resend within the throttle mailed again")
            ?? Expect((await Mails(db, "nobody-here@scenario.test", "verify")).Count == 0, "mailed an unknown address");
    }

    private static async Task<string?> PasswordReset(IdentityFixture f, ScratchDatabase db)
    {
        var email = await UserWithPassword(f, "reset1@scenario.test");
        var before = await Login(f, email, Password);
        await f.Anonymous(m => m.Send(new RequestPasswordResetCommand(email.ToUpperInvariant())).AsTask());
        await f.Anonymous(m => m.Send(new RequestPasswordResetCommand("ghost@scenario.test")).AsTask());
        var token = Link(await Mails(db, email, "reset"), "reset");
        var weak = await Throws<ValidationException>(() => f.Anonymous(m => m.Send(new ResetPasswordCommand(token, "ngan")).AsTask()));
        await f.Anonymous(m => m.Send(new ResetPasswordCommand(token, "mat-khau-moi-sau-reset")).AsTask());
        var old = await Login(f, email, Password);
        var fresh = await Login(f, email, "mat-khau-moi-sau-reset");
        var reuse = await Throws<ForbiddenException>(() => f.Anonymous(m => m.Send(new ResetPasswordCommand(token, "mat-khau-lan-thu-ba")).AsTask()));
        var stale = await Throws<UnauthenticatedException>(() => f.AsSession(before.Token, true, (m, _) => m.Query(new GetMeQuery()).AsTask()));
        return Expect(token.StartsWith("cpr_", StringComparison.Ordinal), "no reset mail")
            ?? Expect((await Mails(db, "ghost@scenario.test", "reset")).Count == 0, "mailed an unknown address")
            ?? Expect(weak is not null && !old.Ok && fresh.Ok, "password not replaced")
            ?? Expect(reuse?.Reason == "IAM_TOKEN_INVALID", "reset link worked twice") ?? Expect(stale is not null, "old session survived the reset");
    }

    private static async Task<string?> InviteMail(IdentityFixture f, ScratchDatabase db, IdentityState s)
    {
        var owner = "Bearer " + s.OwnerKey;
        var code = await f.AsBearer(owner, m => m.Send(new CreateInviteCommand(s.WorkspaceId, "member", 7, null, "guest@scenario.test")).AsTask());
        var bad = await Throws<ValidationException>(() => f.AsBearer(owner, m => m.Send(new CreateInviteCommand(s.WorkspaceId, "member", 7, null, "not-an-email")).AsTask()));
        var mails = await Mails(db, "guest@scenario.test", "invite");
        return Expect(mails.Count == 1 && mails[0].Contains($"/chat/?invite={code}", StringComparison.Ordinal), "invite mail missing the link")
            ?? Expect(bad is not null, "invalid invite email accepted");
    }

    private static async Task<string?> MailOff(IdentityFixture f)
    {
        var reset = await Throws<ForbiddenException>(() => f.Anonymous(m => m.Send(new RequestPasswordResetCommand("admin@copilot.local")).AsTask()));
        var signup = await f.Anonymous(m => m.Send(new RegisterCommand("nomail@scenario.test", "Không mail", Password)).AsTask());
        await f.AsSystem(m => m.Send(new ApproveUserCommand(signup.UserId)).AsTask());
        var login = await Login(f, "nomail@scenario.test", Password);
        return Expect(reset?.Reason == "IAM_MAIL_DISABLED", $"reset without mail: {reset?.Reason}")
            ?? Expect(!signup.VerificationRequired && login.Ok, "sign-up without mail must sign in directly");
    }

    private static async Task<List<string>> Mails(ScratchDatabase db, string to, string kind)
    {
        await using var conn = new NpgsqlConnection(db.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT text_body FROM iam.mail_outbox WHERE lower(to_address) = lower(@to) AND kind = @kind ORDER BY created_at", conn);
        cmd.Parameters.AddWithValue("to", to);
        cmd.Parameters.AddWithValue("kind", kind);
        await using var r = await cmd.ExecuteReaderAsync();
        var bodies = new List<string>();
        while (await r.ReadAsync()) bodies.Add(r.GetString(0));
        return bodies;
    }

    private static string Link(List<string> bodies, string param) =>
        bodies.Count == 0 ? "" : Regex.Match(bodies[^1], $@"[?&]{param}=(cp[a-z]_[0-9a-f]{{40}})").Groups[1].Value;
}
