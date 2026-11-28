using Copilot.Data;

namespace Copilot.Modules.Providers.Persistence;

/// <summary>Typed SQL for connections, models, BYOK policy and usage (Sql/Llm).</summary>
public static partial class LlmSql
{
    [SqlQuery("Llm/InsertConnection.sql")]
    public static partial Task InsertConnectionAsync(this IWriteSession db, Guid id, OwnerKind ownerKind, Guid? workspaceId, Guid? userId, string name,
        ProviderProtocol protocol, ProviderType providerType, string endpoint, byte[] secret, int keyVersion, string keyHint, string defaultModel,
        Guid? createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Llm/GetConnection.sql")]
    public static partial Task<ConnectionRow?> GetConnectionAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Llm/ListConnections.sql")]
    public static partial Task<List<ConnectionRow>> ListConnectionsAsync(this IReadSession db, Guid? workspaceId, Guid? userId, bool includeInstance, CancellationToken ct);

    [SqlQuery("Llm/RotateConnectionKey.sql")]
    public static partial Task<int> RotateConnectionKeyAsync(this IWriteSession db, Guid id, byte[] secret, int keyVersion, string keyHint, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Llm/TransferConnection.sql")]
    public static partial Task<int> TransferConnectionAsync(this IWriteSession db, Guid id, OwnerKind ownerKind, Guid? workspaceId, Guid? userId, CancellationToken ct);

    [SqlQuery("Llm/DeleteConnection.sql")]
    public static partial Task<int> DeleteConnectionAsync(this IWriteSession db, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Llm/FindCandidates.sql")]
    public static partial Task<List<CandidateRow>> FindCandidatesAsync(this IReadSession db, ProviderProtocol protocol, string tier, Guid? workspaceId, Guid? userId,
        Guid? onlyConnection, string? model, CancellationToken ct);

    [SqlQuery("Llm/ListModelChoices.sql")]
    public static partial Task<List<ModelChoiceRow>> ListModelChoicesAsync(this IReadSession db, Guid? workspaceId, Guid userId, CancellationToken ct);

    [SqlQuery("Llm/GetPolicy.sql")]
    public static partial Task<PolicyRow?> GetPolicyAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Llm/UpsertPolicy.sql")]
    public static partial Task UpsertPolicyAsync(this IWriteSession db, Guid workspaceId, bool allowUserKeys, bool allowInstanceFallback, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Llm/UpsertModel.sql")]
    public static partial Task UpsertModelAsync(this IWriteSession db, Guid connectionId, string model, string tier, int? maxStateTokens, int? rpmLimit, bool available,
        decimal? inputPrice, decimal? outputPrice, CancellationToken ct);

    [SqlQuery("Llm/ListModels.sql")]
    public static partial Task<List<ModelRow>> ListModelsAsync(this IReadSession db, Guid connectionId, CancellationToken ct);

    [SqlQuery("Llm/RecordUsage.sql")]
    public static partial Task RecordUsageAsync(this IWriteSession db, DateTimeOffset minute, Guid connectionId, int errors, long inputTokens, long outputTokens, CancellationToken ct);

    [SqlQuery("Llm/ListUsage.sql")]
    public static partial Task<List<UsageRow>> ListUsageAsync(this IReadSession db, Guid connectionId, DateTimeOffset since, CancellationToken ct);
}
