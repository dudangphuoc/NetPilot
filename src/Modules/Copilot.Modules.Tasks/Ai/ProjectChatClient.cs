using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tasks.Ai;

public sealed class ProjectChatClient(IChatClient inner, ProviderScope scope) : DelegatingChatClient(inner)
{
    public ProviderScope Scope => scope;

    public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        base.GetResponseAsync(messages, Apply(options), cancellationToken);

    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        base.GetStreamingResponseAsync(messages, Apply(options), cancellationToken);

    private ChatOptions Apply(ChatOptions? options)
    {
        var applied = scope.ApplyTo(options?.Clone() ?? new ChatOptions());
        if (scope.Model is { Length: > 0 } model) applied.ModelId = model;
        return applied;
    }
}
