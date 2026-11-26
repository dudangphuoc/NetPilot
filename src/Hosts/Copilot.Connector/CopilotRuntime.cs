using Microsoft.Copilot;

namespace Copilot.Connector;

/// <summary>One Copilot SDK runtime in this process (Mode Empty: no built-in tools, no config discovery);
/// sessions carry each user's own token.</summary>
public sealed class CopilotRuntime(ConnectorSettings settings, ILogger<CopilotRuntime> log) : IAsyncDisposable
{
    private CopilotClient? _client;

    public CopilotClient Client => _client ?? throw new InvalidOperationException("Copilot runtime not started");

    public async Task StartAsync(CancellationToken ct)
    {
        Directory.CreateDirectory(settings.Home);
        var runtime = RuntimeConnection.ForInProcess();
        runtime.BaseDirectory = settings.Home;
        _client = new CopilotClient(new CopilotClientOptions { Mode = CopilotClientMode.Empty, Runtime = runtime });
        await _client.StartAsync(ct);
        log.LogInformation("Copilot runtime started in-process ({Home})", settings.Home);
    }

    public async ValueTask DisposeAsync()
    {
        if (_client is not null) await _client.DisposeAsync();
    }
}
