using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed record ProviderScope(Guid? WorkspaceId, Guid? UserId, string? RunId = null, string Tier = "standard", Guid? ThreadId = null, string? Model = null, Guid? ConnectionId = null)
{
    public const string Key = "copilot.scope";

    public static readonly ProviderScope Instance = new(null, null);

    public static ProviderScope From(ChatOptions? options) =>
        options?.AdditionalProperties?.TryGetValue(Key, out var value) == true && value is ProviderScope scope ? scope : Instance;

    public ChatOptions ApplyTo(ChatOptions options)
    {
        (options.AdditionalProperties ??= [])[Key] = this;
        return options;
    }
}
