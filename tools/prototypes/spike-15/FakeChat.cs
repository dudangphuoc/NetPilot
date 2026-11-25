using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

/// <summary>Scripted IChatClient: each call takes the next turn (text, or a tool call); then answers "xong".</summary>
sealed class FakeChat(params object[] turns) : IChatClient
{
    private int _next;
    public int Calls;
    public List<List<ChatMessage>> Seen { get; } = [];

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        await GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref Calls);
        Seen.Add([.. messages]);
        await Task.Yield();
        var turn = _next < turns.Length ? turns[_next++] : "xong";
        AIContent content = turn switch
        {
            FunctionCallContent call => call,
            _ => new TextContent((string)turn),
        };
        yield return new ChatResponseUpdate(ChatRole.Assistant, [content]) { MessageId = "m" + _next };
        yield return new ChatResponseUpdate(ChatRole.Assistant, [new UsageContent(new UsageDetails { InputTokenCount = 10, OutputTokenCount = 3 })]);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;
    public void Dispose() { }
}
