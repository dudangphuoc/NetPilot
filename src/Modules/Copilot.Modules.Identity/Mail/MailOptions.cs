using Copilot.Modules.Identity.Workspaces;
using Microsoft.Extensions.Configuration;

namespace Copilot.Modules.Identity.Mail;

public sealed record MailOptions(string Host, int Port, string User, string Password, string Sender, string PublicUrl, bool RequireVerification)
{
    public bool Enabled => Host.Length > 0;

    public bool VerificationRequired => Enabled && RequireVerification;

    public static MailOptions Read(IConfiguration c, WorkspaceHosts hosts)
    {
        var user = c["Mail:Smtp:User"] ?? "";
        var url = c["Mail:PublicUrl"] is { Length: > 0 } u ? u : hosts.BaseDomain.Length > 0 ? $"https://{hosts.BaseDomain}" : "http://127.0.0.1:5199";
        return new MailOptions(c["Mail:Smtp:Host"]?.Trim() ?? "", int.TryParse(c["Mail:Smtp:Port"], out var port) ? port : 587, user, c["Mail:Smtp:Password"] ?? "",
            c["Mail:From"] is { Length: > 0 } from ? from : $"Copilot <{user}>", url.TrimEnd('/'), c["Identity:RequireEmailVerification"] == "true");
    }
}
