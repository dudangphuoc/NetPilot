using System.Runtime.CompilerServices;
using Copilot.Contracts.Connector.V1;
using Copilot.Modules.Providers.Connectors;
using Grpc.Core;

namespace Copilot.Scenarios;

/// <summary>Fake sidecar: a new turn calls <see cref="Tool"/> and pauses, a continuation answers with the result;
/// after <see cref="Forget"/> a fresh turn answers from the tool result in its transcript.</summary>
public sealed class ToolConnector(string tool, string argumentsJson) : IConnectorClient
{
    private readonly HashSet<string> _paused = [];

    public string Tool => tool;

    public int Continued { get; private set; }

    public int Restarted { get; private set; }

    public List<ChatRequest> Requests { get; } = [];

    public void Forget() { lock (_paused) _paused.Clear(); }

    public async IAsyncEnumerable<ChatResponse> ChatAsync(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        await Task.Yield();
        lock (Requests) Requests.Add(request);
        if (request.ContinuationId.Length > 0)
        {
            lock (_paused) if (!_paused.Remove(request.ContinuationId)) throw new RpcException(new Status(StatusCode.FailedPrecondition, "CONTINUATION_EXPIRED"));
            Continued++;
            yield return new ChatResponse { Delta = "kết quả: " + request.ToolResults[0].ResultJson };
        }
        else if (request.Turns.LastOrDefault(t => t.Role == "tool") is { } done)
        {
            Restarted++;
            yield return new ChatResponse { Delta = "từ bản ghi: " + done.Text };
        }
        else
        {
            var id = "cx" + Guid.NewGuid().ToString("N")[..12];
            lock (_paused) _paused.Add(id);
            yield return new ChatResponse { ToolCall = new ToolCall { CallId = id + "/1", Name = tool, ArgumentsJson = argumentsJson } };
            yield return new ChatResponse { Pause = new Pause { ContinuationId = id } };
            yield break;
        }
        yield return new ChatResponse { Usage = new Usage { InputTokens = 20, OutputTokens = 5, Model = request.Model } };
    }
}
