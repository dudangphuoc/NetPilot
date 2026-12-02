namespace Copilot.Modules.Knowledge.Stores;

public sealed record SourceMeta(Guid SourceId, Guid? ThreadId, Guid? OwnerUserId, bool InstanceWide);
