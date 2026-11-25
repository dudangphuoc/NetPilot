using System.Net;
using System.Net.Sockets;

namespace Copilot.Modules.Tools.Mcp;

/// <summary>SSRF guard for MCP URLs: http(s) only, no loopback / private / link-local IP literals or localhost unless
/// Tools:Mcp:AllowPrivateNetworks. Host names are not resolved here (DNS rebinding: P2 with an egress proxy).</summary>
public sealed record McpUrlGuard(bool AllowPrivateNetworks)
{
    public string? Problem(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https")) return "an http(s) URL";
        if (AllowPrivateNetworks) return null;
        if (u.IsLoopback || u.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || u.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
            return "loopback addresses are not allowed";
        return IPAddress.TryParse(u.Host.Trim('[', ']'), out var ip) && IsPrivate(ip) ? "private, link-local or metadata addresses are not allowed" : null;
    }

    private static bool IsPrivate(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (ip.AddressFamily == AddressFamily.InterNetworkV6) return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal || IPAddress.IsLoopback(ip);
        var b = ip.GetAddressBytes();
        return b[0] is 10 or 127 or 0 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254)
            || (b[0] == 100 && b[1] is >= 64 and <= 127);
    }
}
