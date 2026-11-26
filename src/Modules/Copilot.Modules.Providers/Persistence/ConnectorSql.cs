using Copilot.Data;

namespace Copilot.Modules.Providers.Persistence;

/// <summary>Typed SQL for account connectors (Sql/Llm, C-36).</summary>
public static partial class ConnectorSql
{
    [SqlQuery("Llm/InsertConnectorLogin.sql")]
    public static partial Task InsertConnectorLoginAsync(this IWriteSession db, Guid id, Guid userId, byte[] deviceCode, int keyVersion, int intervalSeconds,
        DateTimeOffset nextPollAt, DateTimeOffset expiresAt, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Llm/GetConnectorLogin.sql")]
    public static partial Task<ConnectorLoginRow?> GetConnectorLoginAsync(this IReadSession db, Guid id, Guid userId, CancellationToken ct);

    [SqlQuery("Llm/SetConnectorLoginPoll.sql")]
    public static partial Task SetConnectorLoginPollAsync(this IWriteSession db, Guid id, int intervalSeconds, DateTimeOffset nextPollAt, CancellationToken ct);

    [SqlQuery("Llm/DeleteConnectorLogins.sql")]
    public static partial Task DeleteConnectorLoginsAsync(this IWriteSession db, Guid userId, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Llm/FindUserConnector.sql")]
    public static partial Task<UserConnectorRow?> FindUserConnectorAsync(this IReadSession db, Guid userId, ProviderType providerType, CancellationToken ct);
}
