using System.Collections.Concurrent;
using Copilot.Modules.Tools.Persistence;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;

namespace Copilot.Modules.Tools.Mcp;

/// <summary>One MCP client per server, rebuilt when the row changes (updated_at); tool lists cached for a minute. An
/// unreachable server yields no tools instead of failing the run.</summary>
public sealed class McpConnections(McpHttp http, SecretBox box, IClock clock, ILoggerFactory logs) : IAsyncDisposable
{
    public static readonly TimeSpan ListTtl = TimeSpan.FromMinutes(1);
    private readonly ConcurrentDictionary<Guid, Entry> _entries = new();
    private readonly ILogger _log = logs.CreateLogger<McpConnections>();

    public async Task<IReadOnlyList<AIFunction>> ToolsAsync(McpServerSecretRow server, CancellationToken ct)
    {
        if (_entries.TryGetValue(server.Id, out var e) && e.UpdatedAt == server.UpdatedAt && clock.UtcNow - e.FetchedAt < ListTtl) return e.Tools;
        try
        {
            var client = e is not null && e.UpdatedAt == server.UpdatedAt ? e.Client : await ConnectAsync(server, ct);
            var listed = await client.ListToolsAsync(cancellationToken: ct);
            IReadOnlyList<AIFunction> tools = [.. listed.Select(t => new McpToolAdapter(t, $"{server.Name}__{t.Name}", t.ProtocolTool.Annotations?.ReadOnlyHint != true))];
            var fresh = new Entry(server.UpdatedAt, client, tools, clock.UtcNow);
            if (_entries.TryGetValue(server.Id, out var old) && !ReferenceEquals(old.Client, client)) await old.Client.DisposeAsync();
            _entries[server.Id] = fresh;
            return tools;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            _log.LogWarning("MCP server {Name} unavailable: {Error}", server.Name, ex.Message);
            return [];
        }
    }

    private async Task<McpClient> ConnectAsync(McpServerSecretRow server, CancellationToken ct)
    {
        var options = new HttpClientTransportOptions { Endpoint = new Uri(server.Url), Name = server.Name, TransportMode = HttpTransportMode.StreamableHttp };
        if (server.AuthSecret is { } sealedValue && server.KeyVersion is { } version)
            options.AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = box.Open(sealedValue, version, server.Id) };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        return await McpClient.CreateAsync(new HttpClientTransport(options, http.Create(), logs, ownsHttpClient: true), null, logs, timeout.Token);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var e in _entries.Values) await e.Client.DisposeAsync();
    }

    private sealed record Entry(DateTimeOffset UpdatedAt, McpClient Client, IReadOnlyList<AIFunction> Tools, DateTimeOffset FetchedAt);
}
