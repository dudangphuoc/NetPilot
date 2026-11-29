namespace Copilot.Modules.Runs.Persistence;

public sealed record ClaimedCompaction(Guid Id, Guid ThreadId, Guid UptoMessageId, Guid? WorkspaceId, Guid RequestedBy, string Instructions);
