namespace Copilot.Modules.Knowledge.Persistence;

public sealed record StoreStatusRow(Guid StoreId, string StoreName, string State, Guid? TargetStoreId, string TargetStoreName, int SourcesTotal, int SourcesDone,
    string Error, DateTimeOffset? UpdatedAt, long Chunks, long PackBytes);
