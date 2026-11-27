using System.Runtime.CompilerServices;
using Copilot.Harness;
using Grpc.Core;
using Microsoft.Extensions.AI;
using V1 = Copilot.Contracts.Connector.V1;

namespace Copilot.Modules.Providers.Connectors;

/// <summary>The user's GitHub Copilot plan as an IChatClient: turns go to the sidecar's SDK session with the agent's
/// tools; tool calls come back as FunctionCallContent for AgentLoop and governance (20/10 way A).</summary>
public sealed class CopilotConnectorChatClient(IConnectorClient sidecar, GitHubTokenSource tokens, Guid connectionId, string secretJson, string model) : IChatClient
{
    private GitHubTokens _tokens = GitHubTokens.Parse(secretJson);

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        await GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    /// <summary>Continues the paused session when the history ends with its tool results; if the sidecar no longer has
    /// it (expired, restarted) the whole conversation starts a new session.</summary>
    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        _tokens = await tokens.FreshAsync(connectionId, _tokens, cancellationToken);
        var history = messages as IList<ChatMessage> ?? [.. messages];
        var request = ConnectorRequests.Continuation(history, options, _tokens.AccessToken, model) ?? ConnectorRequests.Fresh(history, options, _tokens.AccessToken, model);
        await using var stream = sidecar.ChatAsync(request, cancellationToken).GetAsyncEnumerator(cancellationToken);
        var first = await FirstAsync(stream, request, cancellationToken);
        if (first is null)
        {
            request = ConnectorRequests.Fresh(history, options, _tokens.AccessToken, model);
            await using var again = sidecar.ChatAsync(request, cancellationToken).GetAsyncEnumerator(cancellationToken);
            await foreach (var u in ReadAsync(again, await NextAsync(again, cancellationToken), request.Model, cancellationToken)) yield return u;
            yield break;
        }
        await foreach (var u in ReadAsync(stream, first.Value, request.Model, cancellationToken)) yield return u;
    }

    /// <summary>First move of the stream; null when a continuation was refused (start over).</summary>
    private static async Task<bool?> FirstAsync(IAsyncEnumerator<V1.ChatResponse> stream, V1.ChatRequest request, CancellationToken ct)
    {
        try { return await stream.MoveNextAsync(); }
        catch (RpcException e) when (e.StatusCode == StatusCode.FailedPrecondition && request.ContinuationId.Length > 0) { return null; }
        catch (RpcException e) when (!ct.IsCancellationRequested) { throw Map(e); }
    }

    private static async IAsyncEnumerable<ChatResponseUpdate> ReadAsync(IAsyncEnumerator<V1.ChatResponse> stream, bool has, string model,
        [EnumeratorCancellation] CancellationToken ct)
    {
        while (has)
        {
            if (Update(stream.Current, model) is { } update) yield return update;
            has = await NextAsync(stream, ct);
        }
    }

    private static ChatResponseUpdate? Update(V1.ChatResponse item, string model) => item.KindCase switch
    {
        V1.ChatResponse.KindOneofCase.Delta => new ChatResponseUpdate(ChatRole.Assistant, item.Delta) { ModelId = model },
        V1.ChatResponse.KindOneofCase.ToolCall => new ChatResponseUpdate(ChatRole.Assistant, [ConnectorRequests.Call(item.ToolCall)])
            { ModelId = model, FinishReason = ChatFinishReason.ToolCalls },
        V1.ChatResponse.KindOneofCase.Usage => new ChatResponseUpdate(ChatRole.Assistant,
            [new UsageContent(new UsageDetails { InputTokenCount = item.Usage.InputTokens, OutputTokenCount = item.Usage.OutputTokens })])
            { ModelId = item.Usage.Model.Length > 0 ? item.Usage.Model : model, FinishReason = ChatFinishReason.Stop },
        _ => null,
    };

    private static async Task<bool> NextAsync(IAsyncEnumerator<V1.ChatResponse> stream, CancellationToken ct)
    {
        try { return await stream.MoveNextAsync(); }
        catch (RpcException e) when (!ct.IsCancellationRequested) { throw Map(e); }
    }

    /// <summary>Sidecar failures become provider codes: fallback, circuit and UI treat them like any key.</summary>
    private static ProviderException Map(RpcException e) => e.StatusCode switch
    {
        StatusCode.Unauthenticated or StatusCode.PermissionDenied => new(ProviderCodes.KeyInvalid, "GitHub Copilot refused the sign-in: " + e.Status.Detail),
        StatusCode.ResourceExhausted => new(ProviderCodes.RateLimited, "GitHub Copilot plan limit reached: " + e.Status.Detail),
        StatusCode.NotFound => new(ProviderCodes.ModelNotFound, "GitHub Copilot model not available: " + e.Status.Detail),
        StatusCode.InvalidArgument => new(Runtime.ProviderErrors.BadRequest, e.Status.Detail),
        _ => new(ProviderCodes.Unavailable, "GitHub Copilot connector unavailable: " + e.Status.Detail),
    };

    public object? GetService(Type serviceType, object? serviceKey = null) => serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }
}
