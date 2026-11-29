namespace Copilot.Modules.Files.Persistence;

public sealed record FileRow(Guid Id, Guid? WorkspaceId, string Name, string MediaType, int SizeBytes, string Source, DateTimeOffset CreatedAt);
