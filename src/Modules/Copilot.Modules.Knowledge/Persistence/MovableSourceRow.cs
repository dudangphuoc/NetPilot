namespace Copilot.Modules.Knowledge.Persistence;

public sealed record MovableSourceRow(Guid SourceId, Guid? ThreadId, Guid? OwnerUserId, bool InstanceWide, int Chunks);
