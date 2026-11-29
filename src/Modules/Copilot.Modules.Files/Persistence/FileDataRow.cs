namespace Copilot.Modules.Files.Persistence;

public sealed record FileDataRow(Guid Id, Guid? WorkspaceId, string Name, string MediaType, int SizeBytes, string Source, DateTimeOffset CreatedAt,
    byte[]? Content, string? BlobKey);
