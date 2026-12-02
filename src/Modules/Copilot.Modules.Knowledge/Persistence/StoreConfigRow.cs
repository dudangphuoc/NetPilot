namespace Copilot.Modules.Knowledge.Persistence;

public sealed record StoreConfigRow(Guid Id, Guid? WorkspaceId, string Kind, string Endpoint, string Collection, byte[]? Secret, int? KeyVersion, bool IsDefault,
    DateTimeOffset UpdatedAt);
