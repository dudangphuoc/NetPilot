using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.Runtime;

/// <summary>Moves inline &lt;think&gt;…&lt;/think&gt; text (Ollama, vLLM with qwen3/deepseek-r1) out of the answer into
/// TextReasoningContent, so it is neither shown as the reply nor stored in the thread.</summary>
public sealed class ThinkTagChatClient(IChatClient inner) : DelegatingChatClient(inner)
{
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var response = await base.GetResponseAsync(messages, options, cancellationToken);
        foreach (var message in response.Messages)
        {
            var splitter = new ThinkTagSplitter();
            message.Contents = [.. message.Contents.SelectMany(c => c is TextContent t ? splitter.Push(t.Text).Concat(splitter.Flush()) : [c])];
        }
        return response;
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var splitter = new ThinkTagSplitter();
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
