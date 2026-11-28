namespace Copilot.Modules.Knowledge.Persistence;

/// <summary>A knowledge source (one document) and its processing state.</summary>
public sealed record SourceRow(Guid Id, Guid? ThreadId, Guid FileId, string Name, string MediaType, string Status, string Stage, string Error, int Chunks,
    int Entities, int Relations, Guid CreatedBy, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, Guid? OwnerUserId, bool InstanceWide);
