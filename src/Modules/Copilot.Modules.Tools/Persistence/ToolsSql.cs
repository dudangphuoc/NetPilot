using Copilot.Data;

namespace Copilot.Modules.Tools.Persistence;

/// <summary>Typed SQL for MCP servers (Sql/Tools).</summary>
public static partial class ToolsSql
{
    [SqlQuery("Tools/InsertMcpServer.sql")]
    public static partial Task InsertMcpServerAsync(this IWriteSession db, Guid id, Guid workspaceId, string name, string url, byte[]? authSecret, int? keyVersion,
        string? authHint, Guid? createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tools/ListMcpServers.sql")]
    public static partial Task<List<McpServerRow>> ListMcpServersAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Tools/McpServerSecrets.sql")]
    public static partial Task<List<McpServerSecretRow>> McpServerSecretsAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Tools/DeleteMcpServer.sql")]
    public static partial Task<int> DeleteMcpServerAsync(this IWriteSession db, Guid workspaceId, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tools/McpServerNameTaken.sql")]
    public static partial Task<bool> McpServerNameTakenAsync(this IReadSession db, Guid workspaceId, string name, CancellationToken ct);
}
