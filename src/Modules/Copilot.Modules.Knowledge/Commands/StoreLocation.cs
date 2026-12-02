using System.Net;
using System.Net.Sockets;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;
using Npgsql;

namespace Copilot.Modules.Knowledge.Commands;

public static class StoreLocation
{
    public static async Task<bool> SameAsync(StoreConfigRow a, StoreConfigRow b, CancellationToken ct)
    {
        if (a.Id == b.Id) return true;
        if (a.Kind != b.Kind || a.Kind == StoreKinds.Builtin) return a.Kind == b.Kind;
        if (!string.Equals(a.Collection, b.Collection, StringComparison.Ordinal)) return false;
        var (hostA, restA) = Split(a.Kind, a.Endpoint);
        var (hostB, restB) = Split(b.Kind, b.Endpoint);
        return string.Equals(restA, restB, StringComparison.OrdinalIgnoreCase) && await SameHostAsync(hostA, hostB, ct);
    }

    public static async Task<bool> IsMainDatabaseAsync(string connectionString, string mainConnectionString, CancellationToken ct)
    {
        var store = PgVectorConnection.Parse(connectionString);
        var main = new NpgsqlConnectionStringBuilder(mainConnectionString);
        if (!string.Equals(store.Database ?? store.Username, main.Database ?? main.Username, StringComparison.Ordinal)) return false;
        foreach (var entry in PgVectorConnection.HostEntries(connectionString))
        foreach (var mainEntry in PgVectorConnection.HostEntries(main.ConnectionString))
            if ((entry.Port ?? store.Port.ToString(System.Globalization.CultureInfo.InvariantCulture))
                    == (mainEntry.Port ?? main.Port.ToString(System.Globalization.CultureInfo.InvariantCulture))
                && await SameHostAsync(entry.Host, mainEntry.Host, ct))
                return true;
        return false;
    }

    private static (string Host, string Tail) Split(string kind, string endpoint)
    {
        if (kind == StoreKinds.Qdrant && Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)) return (uri.Host.Trim('[', ']'), uri.Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var slash = endpoint.IndexOf('/', StringComparison.Ordinal);
        var authority = slash < 0 ? endpoint : endpoint[..slash];
        var colon = authority.LastIndexOf(':');
        return colon < 0 ? (authority, endpoint) : (authority[..colon], endpoint[(colon + 1)..]);
    }

    private static async Task<bool> SameHostAsync(string a, string b, CancellationToken ct)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return true;
        var left = await AddressesAsync(a, ct);
        var right = await AddressesAsync(b, ct);
        return left.Any(x => right.Any(y => x.Equals(y) || (IPAddress.IsLoopback(x) && IPAddress.IsLoopback(y))));
    }

    private static async Task<IPAddress[]> AddressesAsync(string host, CancellationToken ct)
    {
        if (IPAddress.TryParse(host, out var ip)) return [ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip];
        try { return [.. (await Dns.GetHostAddressesAsync(host, ct)).Select(x => x.IsIPv4MappedToIPv6 ? x.MapToIPv4() : x)]; }
        catch (SocketException) { return []; }
    }
}
