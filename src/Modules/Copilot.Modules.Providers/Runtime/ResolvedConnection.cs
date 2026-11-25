using Copilot.Modules.Providers.Persistence;

namespace Copilot.Modules.Providers.Runtime;

/// <summary>A connection ready to call, holding the decrypted key in memory only. ToString never prints the
/// key.</summary>
public sealed class ResolvedConnection(Guid id, OwnerKind owner, ProviderType type, string endpoint, string apiKey, string model,
    DateTimeOffset rotatedAt, int? maxStateTokens, int? rpmLimit)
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

    public override string ToString() => $"{type} {id} ({owner}) model={model}";
}
