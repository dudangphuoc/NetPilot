using Microsoft.Extensions.Configuration;

namespace Copilot.Modules.Identity.Workspaces;

public sealed class WorkspaceHosts(string baseDomain)
{
    public const string Main = "main";

    public static readonly string[] Reserved = ["admin", "api", "www", "app", "chat", "mcp", "status", "docs", "mail", "static"];

    public string BaseDomain { get; } = baseDomain.Trim().TrimEnd('.').ToLowerInvariant();

    public static WorkspaceHosts From(IConfiguration c) => new(c["Workspaces:BaseDomain"] ?? "");

    public string SlugFor(string host)
    {
        var h = host.Split(':')[0].ToLowerInvariant();
        if (BaseDomain.Length == 0 || !h.EndsWith("." + BaseDomain, StringComparison.Ordinal)) return Main;
        var label = h[..^(BaseDomain.Length + 1)];
        return label.Contains('.') || Reserved.Contains(label) ? Main : label;
    }

    public string UrlFor(string slug) =>
        BaseDomain.Length == 0 ? "" : slug == Main ? $"https://{BaseDomain}" : $"https://{slug}.{BaseDomain}";
}
