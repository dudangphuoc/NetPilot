namespace Copilot.Modules.Runs.Persistence;

/// <summary>A compaction taken by the worker; the model call is made as RequestedBy (BYOK applies).</summary>
public sealed record ClaimedCompaction(Guid Id, Guid ThreadId, Guid UptoMessageId, Guid? WorkspaceId, Guid RequestedBy, string Instructions);
