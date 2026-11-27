using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.Runtime;

/// <summary>Moves inline &lt;think&gt; text (Ollama, vLLM) out of the answer into reasoning; implicitOpen when
/// the model's template opened the tag itself and only the closing tag reaches the output (FIX-15).</summary>
public sealed class ThinkTagChatClient(IChatClient inner, bool implicitOpen = false) : DelegatingChatClient(inner)
{
    /// <summary>Model families that always think and whose chat template already wrote the opening tag.</summary>
    public static bool OpensImplicitly(string model) =>
        model.Contains("qwq", StringComparison.OrdinalIgnoreCase) || model.Contains("deepseek-r1", StringComparison.OrdinalIgnoreCase);

    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var response = await base.GetResponseAsync(messages, options, cancellationToken);
        foreach (var message in response.Messages)
        {
            var splitter = new ThinkTagSplitter(implicitOpen);
            message.Contents = [.. message.Contents.SelectMany(c => c is TextContent t ? splitter.Push(t.Text).Concat(splitter.Flush()) : [c])];
        }
        return response;
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var splitter = new ThinkTagSplitter(implicitOpen);
        ChatResponseUpdate? last = null;
        await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken))
        {
            last = update;
            update.Contents = [.. update.Contents.SelectMany(c => c is TextContent t ? splitter.Push(t.Text) : [c])];
            yield return update;
        }
        var rest = splitter.Flush().ToList();
        if (rest.Count > 0)
            yield return new ChatResponseUpdate(ChatRole.Assistant, rest) { ResponseId = last?.ResponseId, MessageId = last?.MessageId };
    }
}
