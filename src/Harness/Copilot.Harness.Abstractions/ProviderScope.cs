using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Who a model call is made for: picks the BYOK key (user → workspace → instance, C-18) and the usage
/// owner; Model (picked for a turn) narrows the keys to those offering it. Travels in ChatOptions.</summary>
public sealed record ProviderScope(Guid? WorkspaceId, Guid? UserId, string? RunId = null, string Tier = "standard", Guid? ThreadId = null, string? Model = null)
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
