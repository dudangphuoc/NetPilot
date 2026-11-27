using Microsoft.Extensions.Configuration;

namespace Copilot.Modules.Identity.Workspaces;

/// <summary>Workspace per sub-domain (C-40): &lt;slug&gt;.&lt;base&gt; opens it; the bare domain and reserved names
/// open "main". Workspaces:BaseDomain empty = no sub-domains (local, dev).</summary>
public sealed class WorkspaceHosts(string baseDomain)
{
    public const string Main = "main";

    public static readonly string[] Reserved = ["admin", "api", "www", "app", "chat", "mcp", "status", "docs", "mail", "static"];

    public string BaseDomain { get; } = baseDomain.Trim().TrimEnd('.').ToLowerInvariant();

    public static WorkspaceHosts From(IConfiguration c) => new(c["Workspaces:BaseDomain"] ?? "");

    /// <summary>The workspace slug a request host asks for ("main" when it names none).</summary>
    public string SlugFor(string host)
    {
        var h = host.Split(':')[0].ToLowerInvariant();
        if (BaseDomain.Length == 0 || !h.EndsWith("." + BaseDomain, StringComparison.Ordinal)) return Main;
        var label = h[..^(BaseDomain.Length + 1)];
        return label.Contains('.') || Reserved.Contains(label) ? Main : label;
    }

    /// <summary>Address of a workspace: the bare domain for "main", the sub-domain otherwise; empty without a base
    /// domain.</summary>
    public string UrlFor(string slug) =>
        BaseDomain.Length == 0 ? "" : slug == Main ? $"https://{BaseDomain}" : $"https://{slug}.{BaseDomain}";
}
