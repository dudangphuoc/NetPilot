namespace Copilot.Modules.Providers.Persistence;

/// <summary>A connection eligible for a call, with its sealed secret and the model chosen for the tier.</summary>
public sealed record CandidateRow(Guid Id, OwnerKind OwnerKind, ProviderType ProviderType, string Endpoint, byte[] Secret, int KeyVersion,
    string Model, DateTimeOffset RotatedAt, int? MaxStateTokens, int? RpmLimit, decimal? InputPrice, decimal? OutputPrice);
