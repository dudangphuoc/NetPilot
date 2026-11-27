using System.Runtime.CompilerServices;
using Copilot.Harness;
using Grpc.Core;
using Microsoft.Extensions.AI;
using V1 = Copilot.Contracts.Connector.V1;

namespace Copilot.Modules.Providers.Connectors;

/// <summary>The user's GitHub Copilot plan as an IChatClient (20/10 way B): text turns go to the sidecar,
/// one Copilot SDK session without tools; agent tools are not passed on.</summary>
public sealed class CopilotConnectorChatClient(IConnectorClient sidecar, GitHubTokenSource tokens, Guid connectionId, string secretJson, string model) : IChatClient
{
    private GitHubTokens _tokens = GitHubTokens.Parse(secretJson);

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        await GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        _tokens = await tokens.FreshAsync(connectionId, _tokens, cancellationToken);
        var request = Request(messages, options);
        await using var stream = Call(request, cancellationToken).GetAsyncEnumerator(cancellationToken);
        while (await NextAsync(stream, cancellationToken))
        {
            var item = stream.Current;
            if (item.KindCase == V1.ChatResponse.KindOneofCase.Delta)
                yield return new ChatResponseUpdate(ChatRole.Assistant, item.Delta) { ModelId = request.Model };
            else if (item.Usage is { } u)
                yield return new ChatResponseUpdate(ChatRole.Assistant, [new UsageContent(new UsageDetails { InputTokenCount = u.InputTokens, OutputTokenCount = u.OutputTokens })])
                    { ModelId = u.Model.Length > 0 ? u.Model : request.Model, FinishReason = ChatFinishReason.Stop };
        }
    }

    private V1.ChatRequest Request(IEnumerable<ChatMessage> messages, ChatOptions? options)
    {
        var request = new V1.ChatRequest { GithubToken = _tokens.AccessToken, Model = options?.ModelId is { Length: > 0 } picked ? picked : model };
        var system = new List<string>();
        if (options?.Instructions is { Length: > 0 } instructions) system.Add(instructions);
        foreach (var m in messages)
        {
            if (m.Role == ChatRole.System) { system.Add(m.Text); continue; }
            if ((m.Role == ChatRole.User || m.Role == ChatRole.Assistant) && m.Text.Length > 0)
                request.Turns.Add(new V1.Turn { Role = m.Role == ChatRole.User ? "user" : "assistant", Text = m.Text });
        }
        request.System = string.Join("\n\n", system);
        return request;
    }

    private IAsyncEnumerable<V1.ChatResponse> Call(V1.ChatRequest request, CancellationToken ct) => sidecar.ChatAsync(request, ct);

    /// <summary>Sidecar failures become provider codes: fallback, circuit and UI treat them like any key.</summary>
    private static async ValueTask<bool> NextAsync(IAsyncEnumerator<V1.ChatResponse> stream, CancellationToken ct)
    {
        try { return await stream.MoveNextAsync(); }
        catch (RpcException e) when (!ct.IsCancellationRequested)
        {
            throw e.StatusCode switch
            {
                StatusCode.Unauthenticated or StatusCode.PermissionDenied => new ProviderException(ProviderCodes.KeyInvalid, "GitHub Copilot refused the sign-in: " + e.Status.Detail),
                StatusCode.ResourceExhausted => new ProviderException(ProviderCodes.RateLimited, "GitHub Copilot plan limit reached: " + e.Status.Detail),
                StatusCode.NotFound => new ProviderException(ProviderCodes.ModelNotFound, "GitHub Copilot model not available: " + e.Status.Detail),
                StatusCode.InvalidArgument => new ProviderException(Runtime.ProviderErrors.BadRequest, e.Status.Detail),
                _ => new ProviderException(ProviderCodes.Unavailable, "GitHub Copilot connector unavailable: " + e.Status.Detail),
            };
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }
}
