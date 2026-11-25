using Copilot.Data;

namespace Copilot.Modules.Identity.Persistence;

/// <summary>Typed SQL for API keys and embed keys (Sql/Iam).</summary>
public static partial class KeySql
{
    [SqlQuery("Iam/InsertApiKey.sql")]
    public static partial Task InsertApiKeyAsync(this IWriteSession db, Guid id, Guid userId, Guid? workspaceId, string name, string tokenHash, string hint, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/FindApiKeyPrincipal.sql")]
    public static partial Task<ApiKeyPrincipalRow?> FindApiKeyPrincipalAsync(this IReadSession db, string tokenHash, CancellationToken ct);

    [SqlQuery("Iam/TouchApiKey.sql")]
    public static partial Task TouchApiKeyAsync(this IWriteSession db, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/ListApiKeys.sql")]
    public static partial Task<List<ApiKeyRow>> ListApiKeysAsync(this IReadSession db, Guid userId, CancellationToken ct);

    [SqlQuery("Iam/RevokeApiKey.sql")]
    public static partial Task<int> RevokeApiKeyAsync(this IWriteSession db, Guid id, Guid userId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/InsertEmbedKey.sql")]
    public static partial Task InsertEmbedKeyAsync(this IWriteSession db, Guid id, Guid workspaceId, string agent, string name, string tokenHash, string hint,
        string[] allowedOrigins, int ratePerMinute, Guid createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/ListEmbedKeys.sql")]
    public static partial Task<List<EmbedKeyRow>> ListEmbedKeysAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Iam/RevokeEmbedKey.sql")]
    public static partial Task<int> RevokeEmbedKeyAsync(this IWriteSession db, Guid id, Guid workspaceId, DateTimeOffset now, CancellationToken ct);
}
