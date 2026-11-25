using System.Runtime.CompilerServices;
using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Maf;

/// <summary>Applies the run's ProviderScope (BYOK key, usage owner) to every model call of a MAF agent.</summary>
public sealed class ScopedChatClient(IChatClient inner, ProviderScope scope) : DelegatingChatClient(inner)
{
    public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        base.GetResponseAsync(messages, scope.ApplyTo(options?.Clone() ?? new ChatOptions()), cancellationToken);

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var u in base.GetStreamingResponseAsync(messages, scope.ApplyTo(options?.Clone() ?? new ChatOptions()), cancellationToken)) yield return u;
    }
}
