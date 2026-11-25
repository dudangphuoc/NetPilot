using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

/// <summary>An IChatClient whose scripted model each scenario swaps in.</summary>
public sealed class ModelSlot : IChatClient
{
    public IChatClient Current { get; set; } = new Copilot.Harness.Testing.ScriptedChatClient();

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        Current.GetResponseAsync(messages, options, cancellationToken);

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        Current.GetStreamingResponseAsync(messages, options, cancellationToken);

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}
