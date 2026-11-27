using System.Net;

namespace Copilot.Modules.Identity.Mail;

/// <summary>The three mails of C-46 (verify sign-up, reset password, workspace invite), Vietnamese first then English,
/// as plain text plus a small HTML version with one button.</summary>
public static class MailTemplates
{
    public static OutgoingMail Verify(MailOptions o, string to, string name, string token) => Build(to,
        "Xác minh email Copilot / Verify your Copilot email",
        $"Chào {name}, bấm nút dưới để xác minh địa chỉ email và bắt đầu dùng Copilot. Link hết hạn sau 24 giờ.",
        $"Hi {name}, confirm your email address to start using Copilot. The link expires in 24 hours.",
        "Xác minh email / Verify email", $"{o.PublicUrl}/chat/?verify={token}");

    public static OutgoingMail Reset(MailOptions o, string to, string name, string token) => Build(to,
        "Đặt lại mật khẩu Copilot / Reset your Copilot password",
        $"Chào {name}, có yêu cầu đặt lại mật khẩu cho tài khoản này. Link dùng một lần, hết hạn sau 1 giờ. Nếu không phải bạn, hãy bỏ qua thư.",
        $"Hi {name}, someone asked to reset the password of this account. The link works once and expires in 1 hour. If it wasn't you, ignore this mail.",
        "Đặt mật khẩu mới / Set a new password", $"{o.PublicUrl}/chat/?reset={token}");

    public static OutgoingMail Invite(MailOptions o, string to, string inviter, string workspace, string role, string code) => Build(to,
        $"{inviter} mời bạn vào {workspace} trên Copilot / You're invited to {workspace}",
        $"{inviter} mời bạn tham gia workspace {workspace} trên Copilot với vai trò {role}. Mã mời: {code}.",
        $"{inviter} invited you to the {workspace} workspace on Copilot as {role}. Invite code: {code}.",
        "Nhận lời mời / Accept invite", $"{o.PublicUrl}/chat/?invite={code}");

    private static OutgoingMail Build(string to, string subject, string vi, string en, string button, string link)
    {
        var text = $"{vi}\n{link}\n\n—\n{en}\n{link}\n";
        var html = $"""
            <!doctype html><html><body style="font-family:system-ui,-apple-system,Segoe UI,sans-serif;color:#1f2330;max-width:520px;margin:0 auto;padding:24px">
            <p style="font-size:15px;line-height:1.5">{Enc(vi)}</p>
            <p style="margin:24px 0"><a href="{Enc(link)}" style="background:#6d4aff;color:#fff;padding:10px 18px;border-radius:8px;text-decoration:none;font-weight:600">{Enc(button)}</a></p>
            <p style="font-size:13px;color:#6b7080;line-height:1.5">{Enc(en)}</p>
            <p style="font-size:12px;color:#8a8f9c;word-break:break-all">{Enc(link)}</p>
            </body></html>
            """;
        return new OutgoingMail(to, subject, text, html);
    }

    private static string Enc(string s) => WebUtility.HtmlEncode(s);
}
