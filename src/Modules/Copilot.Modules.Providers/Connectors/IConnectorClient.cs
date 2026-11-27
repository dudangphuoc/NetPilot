using Copilot.Contracts.Connector.V1;

namespace Copilot.Modules.Providers.Connectors;

/// <summary>The connector sidecar (C-36) as the server sees it; scenarios swap in a fake.</summary>
public interface IConnectorClient
{
    IAsyncEnumerable<ChatResponse> ChatAsync(ChatRequest request, CancellationToken ct);
}
