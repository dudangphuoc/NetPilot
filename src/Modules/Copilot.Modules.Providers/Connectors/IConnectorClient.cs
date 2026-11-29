using Copilot.Contracts.Connector.V1;

namespace Copilot.Modules.Providers.Connectors;

public interface IConnectorClient
{
    IAsyncEnumerable<ChatResponse> ChatAsync(ChatRequest request, CancellationToken ct);
}
