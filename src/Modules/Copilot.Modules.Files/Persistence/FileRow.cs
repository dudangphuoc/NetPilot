namespace Copilot.Modules.Files.Persistence;

/// <summary>A stored file without its content.</summary>
public sealed record FileRow(Guid Id, Guid? WorkspaceId, string Name, string MediaType, int SizeBytes, string Source, DateTimeOffset CreatedAt);
