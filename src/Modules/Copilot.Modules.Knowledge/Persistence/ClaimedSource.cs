namespace Copilot.Modules.Knowledge.Persistence;

/// <summary>A source the worker claimed for processing.</summary>
public sealed record ClaimedSource(Guid Id, Guid WorkspaceId, Guid? ThreadId, Guid FileId, string Name, string MediaType, Guid CreatedBy);
