namespace Copilot.Modules.Providers.Persistence;

/// <summary>A connection as the API shows it: key hint only, never the secret.</summary>
public sealed record ConnectionRow(Guid Id, OwnerKind OwnerKind, Guid? WorkspaceId, Guid? UserId, string Name, ProviderProtocol Protocol,
    ProviderType ProviderType, string Endpoint, string KeyHint, string DefaultModel, DateTimeOffset CreatedAt, DateTimeOffset RotatedAt);
