using Microsoft.Extensions.AI;
using OpenAI.Chat;
using MeaiChatMessage = Microsoft.Extensions.AI.ChatMessage;

namespace Copilot.Modules.Providers;

/// <summary>Model middleware setting reasoning_effort ("none" turns thinking off); Ollama ignores it, so for Qwen3
/// "none" also adds the model's /no_think switch to the outgoing system message (C-51).</summary>
public sealed class ReasoningEffortChatClient(IChatClient inner, string effort, string model = "") : DelegatingChatClient(inner)
{
    public override Task<ChatResponse> GetResponseAsync(IEnumerable<MeaiChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        base.GetResponseAsync(NoThink(messages, options), With(options), cancellationToken);

    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<MeaiChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        base.GetStreamingResponseAsync(NoThink(messages, options), With(options), cancellationToken);

    private IEnumerable<MeaiChatMessage> NoThink(IEnumerable<MeaiChatMessage> messages, ChatOptions? options)
    {
        if (effort != "none" || !(options?.ModelId ?? model).Contains("qwen3", StringComparison.OrdinalIgnoreCase)) return messages;
        var list = messages.ToList();
        var i = list.FindIndex(m => m.Role == ChatRole.System);
        if (i < 0) list.Insert(0, new MeaiChatMessage(ChatRole.System, "/no_think"));
        else if (!list[i].Text.Contains("/no_think", StringComparison.Ordinal)) list[i] = new MeaiChatMessage(ChatRole.System, list[i].Text + "\n/no_think");
        return list;
    }

    private ChatOptions With(ChatOptions? options)
    {
        var o = options?.Clone() ?? new ChatOptions();
        o.RawRepresentationFactory = _ => new ChatCompletionOptions { ReasoningEffortLevel = new ChatReasoningEffortLevel(effort) };
        return o;
    }
}
