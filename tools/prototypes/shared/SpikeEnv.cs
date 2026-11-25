using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;

namespace Copilot.Spikes;

/// <summary>Local OpenAI-compatible endpoint (Ollama by default) used by every spike.</summary>
public static class SpikeEnv
{
    public static string Endpoint => Environment.GetEnvironmentVariable("SPIKE_ENDPOINT") ?? "http://localhost:11434/v1";

    public static string Model => Environment.GetEnvironmentVariable("SPIKE_MODEL") ?? "tev1:0.8b";

    public static IChatClient CreateChatClient() =>
        new OpenAIClient(new ApiKeyCredential("ollama"), new OpenAIClientOptions { Endpoint = new Uri(Endpoint) })
            .GetChatClient(Model)
            .AsIChatClient()
            .AsBuilder()
            .Use(inner => new NoThinkingChatClient(inner))
            .Build();
}

/// <summary>Model middleware as DelegatingChatClient (clone of DisableThinkingModePolicy): reasoning_effort=none.</summary>
public sealed class NoThinkingChatClient(IChatClient inner) : DelegatingChatClient(inner)
{
    public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        base.GetResponseAsync(messages, With(options), cancellationToken);

    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        base.GetStreamingResponseAsync(messages, With(options), cancellationToken);

    private static ChatOptions With(ChatOptions? options)
    {
        var o = options?.Clone() ?? new ChatOptions();
        o.RawRepresentationFactory = _ => new OpenAI.Chat.ChatCompletionOptions { ReasoningEffortLevel = new OpenAI.Chat.ChatReasoningEffortLevel("none") };
        return o;
    }
}
