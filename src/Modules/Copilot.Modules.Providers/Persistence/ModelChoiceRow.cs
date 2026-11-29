namespace Copilot.Modules.Providers.Persistence;

public sealed record ModelChoiceRow(OwnerKind OwnerKind, string Connection, string Model, string Tier);
