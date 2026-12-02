using Copilot.Data;
using Copilot.Modules.Knowledge.Context;

namespace Copilot.Modules.Knowledge.Persistence;

public static partial class ContextSql
{
    [SqlQuery("Knowledge/Context/ContextGetSettings.sql")]
    public static partial Task<ContextSettingsValues?> ContextGetSettingsAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextSetSettings.sql")]
    public static partial Task ContextSetSettingsAsync(this IWriteSession db, int sharedTokens, int workspaceTokens, int personalTokens, int mcpTokens,
        int summaryTokens, int staleDays, int keepVersions, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextInsertPack.sql")]
    public static partial Task ContextInsertPackAsync(this IWriteSession db, Guid id, string layer, Guid? workspaceId, Guid? ownerUserId, string name, string title,
        string description, bool autoInject, string mcpServer, Guid createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextUpdatePack.sql")]
    public static partial Task<int> ContextUpdatePackAsync(this IWriteSession db, Guid id, Guid? workspaceId, string name, string title, string description,
        bool autoInject, string mcpServer, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextGetPack.sql")]
    public static partial Task<ContextPackRow?> ContextGetPackAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextListPacks.sql")]
    public static partial Task<List<ContextPackRow>> ContextListPacksAsync(this IReadSession db, Guid? workspaceId, Guid userId, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextPackNameTaken.sql")]
    public static partial Task<bool> ContextPackNameTakenAsync(this IReadSession db, string layer, Guid? workspaceId, Guid? ownerUserId, string name, Guid id,
        CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextCountPacks.sql")]
    public static partial Task<int> ContextCountPacksAsync(this IReadSession db, string layer, Guid? workspaceId, Guid? ownerUserId, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextDeletePack.sql")]
    public static partial Task<int> ContextDeletePackAsync(this IWriteSession db, Guid id, Guid? workspaceId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextPackInUse.sql")]
    public static partial Task<bool> ContextPackInUseAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextLockPack.sql")]
    public static partial Task<Guid?> ContextLockPackAsync(this IWriteSession db, Guid id, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextBumpPack.sql")]
    public static partial Task ContextBumpPackAsync(this IWriteSession db, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextInsertItem.sql")]
    public static partial Task ContextInsertItemAsync(this IWriteSession db, Guid id, Guid packId, string path, string kind, bool kindManual, string title,
        string summary, bool summaryManual, string summarySourceSha256, string content, string contentSha256, string externalVersion, Guid? connectorId,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextUpdateItem.sql")]
    public static partial Task<int> ContextUpdateItemAsync(this IWriteSession db, Guid id, string path, string kind, bool kindManual, string title, string summary,
        bool summaryManual, string summarySourceSha256, string content, string contentSha256, int version, string externalVersion, Guid? connectorId,
        bool requeue, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextGetItem.sql")]
    public static partial Task<ContextItemRow?> ContextGetItemAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextItemByPath.sql")]
    public static partial Task<ContextItemRow?> ContextItemByPathAsync(this IReadSession db, Guid packId, string path, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextListItems.sql")]
    public static partial Task<List<ContextItemRow>> ContextListItemsAsync(this IReadSession db, Guid packId, string kind, string query, string after, int limit,
        CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextCountItems.sql")]
    public static partial Task<int> ContextCountItemsAsync(this IReadSession db, Guid packId, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextDeleteItem.sql")]
    public static partial Task<int> ContextDeleteItemAsync(this IWriteSession db, Guid id, Guid packId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextDeletePackChunks.sql")]
    public static partial Task ContextDeletePackChunksAsync(this IWriteSession db, Guid packId, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextLockPackScope.sql")]
    public static partial Task ContextLockPackScopeAsync(this IWriteSession db, string layer, Guid? workspaceId, Guid? ownerUserId, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextSetFlags.sql")]
    public static partial Task ContextSetFlagsAsync(this IWriteSession db, Guid id, bool kindManual, bool summaryManual, string summarySourceSha256,
        CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextSetExternalVersion.sql")]
    public static partial Task ContextSetExternalVersionAsync(this IWriteSession db, Guid id, string externalVersion, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextInsertVersion.sql")]
    public static partial Task ContextInsertVersionAsync(this IWriteSession db, Guid itemId, int version, string kind, string title, string summary, string content,
        string contentSha256, Guid createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextTrimVersions.sql")]
    public static partial Task ContextTrimVersionsAsync(this IWriteSession db, Guid itemId, int keep, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextListVersions.sql")]
    public static partial Task<List<ContextVersionRow>> ContextListVersionsAsync(this IReadSession db, Guid itemId, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextGetVersion.sql")]
    public static partial Task<ContextVersionRow?> ContextGetVersionAsync(this IReadSession db, Guid itemId, int version, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextVisibleEntries.sql")]
    public static partial Task<List<ContextEntryRow>> ContextVisibleEntriesAsync(this IReadSession db, Guid? workspaceId, Guid userId, string layer, string kind,
        string after, int limit, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextEntryByUri.sql")]
    public static partial Task<ContextEntryRow?> ContextEntryByUriAsync(this IReadSession db, Guid? workspaceId, Guid userId, string layer, string pack, string path,
        CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextSearchChunks.sql")]
    public static partial Task<List<ContextChunkHitRow>> ContextSearchChunksAsync(this IReadSession db, string query, Guid? workspaceId, Guid userId, int limit,
        CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextSkillEntries.sql")]
    public static partial Task<List<ContextEntryRow>> ContextSkillEntriesAsync(this IReadSession db, Guid? workspaceId, Guid userId, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextClaimEmbed.sql")]
    public static partial Task<ContextClaimRow?> ContextClaimEmbedAsync(this IWriteSession db, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextExistingChunks.sql")]
    public static partial Task<List<EmbeddingRow>> ContextExistingChunksAsync(this IReadSession db, Guid itemId, string[] hashes, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextDeleteChunks.sql")]
    public static partial Task ContextDeleteChunksAsync(this IWriteSession db, Guid itemId, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextInsertChunks.sql")]
    public static partial Task ContextInsertChunksAsync(this IWriteSession db, Guid itemId, int[] ordinals, string[] texts, string[] textHashes, string[] embeddings,
        CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextFinishEmbed.sql")]
    public static partial Task<int> ContextFinishEmbedAsync(this IWriteSession db, Guid id, int version, DateTimeOffset lockedAt, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextReleaseEmbed.sql")]
    public static partial Task ContextReleaseEmbedAsync(this IWriteSession db, Guid id, DateTimeOffset lockedAt, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextFailEmbed.sql")]
    public static partial Task ContextFailEmbedAsync(this IWriteSession db, Guid id, string error, DateTimeOffset now, DateTimeOffset lockedAt, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextMarkStale.sql")]
    public static partial Task<int> ContextMarkStaleAsync(this IWriteSession db, DateTimeOffset cutoff, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextTouchItems.sql")]
    public static partial Task ContextTouchItemsAsync(this IWriteSession db, Guid[] ids, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextConnectorItems.sql")]
    public static partial Task<List<ConnectorSourceRow>> ContextConnectorItemsAsync(this IReadSession db, Guid packId, Guid connectorId, int limit,
        CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextDetachConnector.sql")]
    public static partial Task<int> ContextDetachConnectorAsync(this IWriteSession db, Guid packId, Guid connectorId, CancellationToken ct);

    [SqlQuery("Knowledge/Context/ContextDeleteConnectorItem.sql")]
    public static partial Task<int> ContextDeleteConnectorItemAsync(this IWriteSession db, Guid id, Guid packId, Guid connectorId, DateTimeOffset now,
        CancellationToken ct);
}
