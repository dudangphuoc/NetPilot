namespace Copilot.Modules.Providers.Persistence;

/// <summary>A chat model the caller can pick for a turn, with the connection and owner that would serve it.</summary>
public sealed record ModelChoiceRow(OwnerKind OwnerKind, string Connection, string Model, string Tier);
