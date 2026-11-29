namespace Copilot.Modules.Providers.Persistence;

public sealed record ModelRow(string Model, string Tier, int? MaxStateTokens, int? RpmLimit, bool Available, decimal? InputPrice, decimal? OutputPrice);
