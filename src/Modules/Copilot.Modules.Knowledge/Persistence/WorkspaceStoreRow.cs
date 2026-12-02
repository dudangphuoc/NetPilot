namespace Copilot.Modules.Knowledge.Persistence;

public sealed record WorkspaceStoreRow(Guid StoreId, Guid? TargetStoreId, string State);
