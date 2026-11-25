using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Modules.Providers.Runtime;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.Anthropic;

/// <summary>IChatClient over the Anthropic Messages API (streaming SSE), written by hand because the official SDK
/// breaks under AOT (spike S4, C-21). JSON is built with JsonNode / read with JsonDocument: no reflection.</summary>
public sealed class AnthropicChatClient(HttpClient http, string endpoint, string apiKey, string model) : IChatClient
{
    public const string Version = "2023-06-01";
    private readonly Uri _messages = new(endpoint.TrimEnd('/') + (endpoint.TrimEnd('/').EndsWith("/v1", StringComparison.Ordinal) ? "" : "/v1") + "/messages");

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        await GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _messages)
        {
            Content = new StringContent(AnthropicRequest.Build(messages, options, model).ToJsonString(), Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("x-api-key", apiKey);
        request.Headers.Add("anthropic-version", Version);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!ProviderErrors.IsSuccess(response.StatusCode)) throw await ProviderErrors.FromResponseAsync(response, cancellationToken);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var state = new AnthropicStreamState();
        await foreach (var data in SseReader.ReadAsync(stream, cancellationToken))
        {
            using var doc = JsonDocument.Parse(data);
            if (state.Apply(doc.RootElement) is { } update) yield return update;
        }
        yield return state.Final();
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceType == typeof(ChatClientMetadata) ? new ChatClientMetadata("anthropic", _messages, model) : null;

    public void Dispose() { }
}
