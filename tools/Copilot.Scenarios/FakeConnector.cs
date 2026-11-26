using System.Runtime.CompilerServices;
using Copilot.Contracts.Connector.V1;
using Copilot.Modules.Providers.Connectors;

namespace Copilot.Scenarios;

/// <summary>Stands in for the connector sidecar: answers with the token it got, records each request.</summary>
public sealed class FakeConnector : IConnectorClient
{
    public List<ChatRequest> Requests { get; } = [];

    public async IAsyncEnumerable<ChatResponse> ChatAsync(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        lock (Requests) Requests.Add(request);
        await Task.Yield();
        yield return new ChatResponse { Delta = "copilot:" };
        yield return new ChatResponse { Delta = request.GithubToken };
        yield return new ChatResponse { Usage = new Usage { InputTokens = 12, OutputTokens = 2, Model = request.Model } };
    }
}
