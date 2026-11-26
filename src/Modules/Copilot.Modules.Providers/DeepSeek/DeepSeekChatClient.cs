using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Copilot.Modules.Providers.Anthropic;
using Copilot.Modules.Providers.Runtime;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.DeepSeek;

/// <summary>IChatClient over DeepSeek chat completions (C-28). Hand-written because the OpenAI SDK drops
/// reasoning_content, which DeepSeek requires on every earlier assistant turn when tools are used.</summary>
public sealed class DeepSeekChatClient(HttpClient http, string endpoint, string apiKey, string model) : IChatClient
{
    public const string DefaultEndpoint = "https://api.deepseek.com";
    private readonly Uri _chat = new(endpoint.TrimEnd('/') + "/chat/completions");

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        await GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _chat)
        {
            Content = new StringContent(DeepSeekRequest.Build(messages, options, model).ToJsonString(), Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!ProviderErrors.IsSuccess(response.StatusCode)) throw await ProviderErrors.FromResponseAsync(response, cancellationToken);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var state = new DeepSeekStreamState();
        await foreach (var data in SseReader.ReadAsync(stream, cancellationToken))
        {
            if (data == "[DONE]") break;
            using var doc = JsonDocument.Parse(data);
            foreach (var update in state.Apply(doc.RootElement)) yield return update;
        }
        foreach (var update in state.Final()) yield return update;
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceType == typeof(ChatClientMetadata) ? new ChatClientMetadata("deepseek", _chat, model) : null;

    public void Dispose() { }
}
