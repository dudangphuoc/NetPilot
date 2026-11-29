namespace Copilot.Modules.Providers.Persistence;

public sealed record CandidateRow(Guid Id, OwnerKind OwnerKind, ProviderType ProviderType, string Endpoint, byte[] Secret, int KeyVersion,
    string Model, DateTimeOffset RotatedAt, int? MaxStateTokens, int? RpmLimit, decimal? InputPrice, decimal? OutputPrice);
