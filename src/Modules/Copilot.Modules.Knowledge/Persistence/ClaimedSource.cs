namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ClaimedSource(Guid Id, Guid WorkspaceId, Guid? ThreadId, Guid FileId, string Name, string MediaType, Guid CreatedBy, Guid? OwnerUserId,
    bool InstanceWide);
