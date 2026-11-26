namespace Copilot.Modules.Files.Persistence;

/// <summary>A stored file with its bytes.</summary>
public sealed record FileContentRow(Guid Id, Guid? WorkspaceId, string Name, string MediaType, int SizeBytes, string Source, DateTimeOffset CreatedAt,
    byte[] Content);
