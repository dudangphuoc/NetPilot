using System.Net;
using System.Net.Sockets;

namespace Copilot.Modules.Knowledge.Stores;

public static class PrivateAddress
{
    public static bool Is(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any) || ip.Equals(IPAddress.IPv6None)) return true;
        return ip.AddressFamily == AddressFamily.InterNetworkV6 ? IsPrivateV6(ip) : IsPrivateV4(ip.GetAddressBytes());
    }

    private static bool IsPrivateV6(IPAddress ip)
    {
        if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal || ip.IsIPv6Multicast) return true;
        var b = ip.GetAddressBytes();
        if (b[0] == 0x20 && b[1] == 0x02) return IsPrivateV4(b[2..6]);
        if (b[0] == 0x00 && b[1] == 0x64 && b[2] == 0xff && b[3] == 0x9b) return IsPrivateV4(b[12..16]);
        if (b.AsSpan(0, 12).IndexOfAnyExcept((byte)0) < 0) return IsPrivateV4(b[12..16]);
        if (b.AsSpan(0, 10).IndexOfAnyExcept((byte)0) < 0 && b[10] == 0xff && b[11] == 0xff) return IsPrivateV4(b[12..16]);
        return b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x0d && b[3] == 0xb8;
    }

    private static bool IsPrivateV4(byte[] b) =>
        b[0] is 10 or 127 or 0 || b[0] >= 224 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168)
        || (b[0] == 169 && b[1] == 254) || (b[0] == 100 && b[1] is >= 64 and <= 127) || (b[0] == 192 && b[1] == 0 && b[2] == 0)
        || (b[0] == 198 && b[1] is 18 or 19);
}
