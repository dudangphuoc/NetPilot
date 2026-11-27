namespace Copilot.Modules.Files.Persistence;

/// <summary>A stored file as the row holds it: bytes inline, or the key of the object that holds them.</summary>
public sealed record FileDataRow(Guid Id, Guid? WorkspaceId, string Name, string MediaType, int SizeBytes, string Source, DateTimeOffset CreatedAt,
    byte[]? Content, string? BlobKey);
