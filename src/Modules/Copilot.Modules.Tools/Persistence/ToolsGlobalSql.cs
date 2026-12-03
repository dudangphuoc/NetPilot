using Copilot.Data;

namespace Copilot.Modules.Tools.Persistence;

public static partial class ToolsGlobalSql
{
    [SqlQuery("Tools/McpServerSecretsLinked.sql")]
    public static partial Task<List<McpServerSecretRow>> McpServerSecretsLinkedAsync(this IReadSession db, Guid workspaceId, Guid globalWorkspaceId,
        CancellationToken ct);

    [SqlQuery("Tools/GlobalMcpUpdate.sql")]
    public static partial Task<int?> GlobalMcpUpdateAsync(this IWriteSession db, Guid workspaceId, Guid id, string name, string url, byte[]? authSecret,
        int? keyVersion, string? authHint, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tools/GlobalMcpNameTaken.sql")]
    public static partial Task<bool> GlobalMcpNameTakenAsync(this IReadSession db, Guid workspaceId, string name, Guid id, CancellationToken ct);

    [SqlQuery("Tools/McpLinksReplace.sql")]
    public static partial Task McpLinksReplaceAsync(this IWriteSession db, Guid workspaceId, Guid[] serverIds, Guid globalWorkspaceId, Guid? createdBy,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tools/McpLinksList.sql")]
    public static partial Task<List<McpLinkRow>> McpLinksListAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Iam/IntegrationsWorkspace.sql")]
    public static partial Task<Guid?> IntegrationsWorkspaceAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Iam/ToolsIntegrationsAdmin.sql")]
    public static partial Task<bool> ToolsIntegrationsAdminAsync(this IReadSession db, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks/WorkspaceAdminCheck.sql")]
    public static partial Task<string?> WorkspaceAdminCheckAsync(this IReadSession db, Guid workspaceId, Guid userId, CancellationToken ct);
}
