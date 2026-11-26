using Copilot.Modules.Providers.Persistence;

namespace Copilot.Modules.Providers.Runtime;

/// <summary>A connection ready to call, holding the decrypted key in memory only. ToString never prints the
/// key.</summary>
public sealed class ResolvedConnection(Guid id, OwnerKind owner, ProviderType type, string endpoint, string apiKey, string model,
    DateTimeOffset rotatedAt, int? maxStateTokens, int? rpmLimit, decimal? inputPrice = null, decimal? outputPrice = null)
{
    public Guid Id => id;
    public OwnerKind Owner => owner;
    public ProviderType Type => type;
    public string Endpoint => endpoint;
    public string ApiKey => apiKey;
    public string Model => model;
    public DateTimeOffset RotatedAt => rotatedAt;
    public int? MaxStateTokens => maxStateTokens;
    public int? RpmLimit => rpmLimit;

    /// <summary>Micro-USD for a call (prices are USD per million tokens, C-34); null when the model has no price.</summary>
    public long? CostMicros(long input, long output) =>
        inputPrice is null && outputPrice is null ? null : (long)Math.Round(input * (inputPrice ?? 0) + output * (outputPrice ?? 0));

    public override string ToString() => $"{type} {id} ({owner}) model={model}";
}
