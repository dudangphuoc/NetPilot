namespace Copilot.Modules.Knowledge.Persistence;

public sealed record StoreMoveRow(Guid WorkspaceId, Guid StoreId, Guid? TargetStoreId);
