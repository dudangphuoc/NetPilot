namespace Copilot.Modules.Providers.Persistence;

public sealed record ConnectionRow(Guid Id, OwnerKind OwnerKind, Guid? WorkspaceId, Guid? UserId, string Name, ProviderProtocol Protocol,
    ProviderType ProviderType, string Endpoint, string KeyHint, string DefaultModel, DateTimeOffset CreatedAt, DateTimeOffset RotatedAt);
