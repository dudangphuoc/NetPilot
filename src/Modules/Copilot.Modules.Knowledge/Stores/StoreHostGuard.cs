using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using Copilot.Cqrs;

namespace Copilot.Modules.Knowledge.Stores;

public sealed class StoreHostGuard(bool allowPrivate, string code = "KNOWLEDGE_STORE_HOST", string subject = "A workspace store")
{
    public bool AllowPrivate => allowPrivate;

    public async Task CheckAsync(string kind, string endpoint, string secret, CancellationToken ct)
    {
        if (allowPrivate) return;
        foreach (var host in Hosts(kind, endpoint, secret)) await AddressesAsync(host, ct);
    }

    public static IReadOnlyList<string> Hosts(string kind, string endpoint, string secret) => kind switch
    {
        StoreKinds.PgVector => [.. PgVectorConnection.HostEntries(secret).Select(e => e.Host)],
        _ => Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ? [uri.Host.Trim('[', ']')] : [""],
    };

    public async Task<IPAddress[]> AddressesAsync(string host, CancellationToken ct)
    {
        if (host.Length == 0 || host.StartsWith('/') || host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
            throw Denied(host);
        var addresses = IPAddress.TryParse(host, out var literal) ? [literal] : await ResolveAsync(host, ct);
        if (addresses.Length == 0 || addresses.Any(PrivateAddress.Is)) throw Denied(host);
        return addresses;
    }

    public async Task<string> PinPostgresAsync(string connectionString, CancellationToken ct)
    {
        List<string> pinned = [];
        foreach (var (host, port) in PgVectorConnection.HostEntries(connectionString))
            foreach (var ip in (await AddressesAsync(host, ct)).Select(a => a.IsIPv4MappedToIPv6 ? a.MapToIPv4() : a).Distinct().OrderBy(a => a.ToString(), StringComparer.Ordinal))
            {
                var text = ip.AddressFamily == AddressFamily.InterNetworkV6 ? "[" + ip + "]" : ip.ToString();
                pinned.Add(port is null ? text : text + ":" + port);
            }
        return PgVectorConnection.WithHosts(connectionString, string.Join(',', pinned));
    }

    public SocketsHttpHandler CreateHandler() => new()
    {
        ConnectCallback = ConnectAsync, UseProxy = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5), EnableMultipleHttp2Connections = true,
    };

    public async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken ct)
    {
        var addresses = await AddressesAsync(context.DnsEndPoint.Host.Trim('[', ']'), ct);
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, ct);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private async Task<IPAddress[]> ResolveAsync(string host, CancellationToken ct)
    {
        try { return await Dns.GetHostAddressesAsync(host, ct); }
        catch (SocketException) { throw new InvalidArgumentException(code, $"Cannot resolve host {host}"); }
    }

    private InvalidArgumentException Denied(string host) =>
        new(code, $"{subject} cannot use {(host.Length == 0 ? "this endpoint" : host)}: loopback, private, link-local and metadata addresses are not allowed");
}
