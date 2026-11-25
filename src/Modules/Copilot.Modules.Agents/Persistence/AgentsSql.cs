using Copilot.Data;

namespace Copilot.Modules.Agents.Persistence;

/// <summary>Typed SQL for agent versions and prompt templates (Sql/Agents).</summary>
public static partial class AgentsSql
{
    [SqlQuery("Agents/GetDraft.sql")]
    public static partial Task<AgentRow?> GetDraftAsync(this IReadSession db, Guid workspaceId, string key, CancellationToken ct);

    [SqlQuery("Agents/MaxVersion.sql")]
    public static partial Task<int> MaxVersionAsync(this IReadSession db, Guid workspaceId, string key, CancellationToken ct);

    [SqlQuery("Agents/InsertDefinition.sql")]
    public static partial Task InsertDefinitionAsync(this IWriteSession db, Guid id, Guid workspaceId, string key, int version, string name, string description,
        string spec, Guid? createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Agents/UpdateDraft.sql")]
    public static partial Task<int> UpdateDraftAsync(this IWriteSession db, Guid workspaceId, string key, string name, string description, string spec, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Agents/PublishDraft.sql")]
    public static partial Task<int> PublishDraftAsync(this IWriteSession db, Guid workspaceId, string key, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Agents/GetPublished.sql")]
    public static partial Task<AgentRow?> GetPublishedAsync(this IReadSession db, Guid workspaceId, string key, int? version, CancellationToken ct);

    [SqlQuery("Agents/ListAgents.sql")]
    public static partial Task<List<AgentSummaryRow>> ListAgentsAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Agents/MaxTemplateVersion.sql")]
    public static partial Task<int> MaxTemplateVersionAsync(this IReadSession db, Guid workspaceId, string key, CancellationToken ct);

    [SqlQuery("Agents/InsertTemplate.sql")]
    public static partial Task InsertTemplateAsync(this IWriteSession db, Guid id, Guid workspaceId, string key, int version, string body, Guid? createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Agents/LatestTemplates.sql")]
    public static partial Task<List<TemplateRow>> LatestTemplatesAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);
}
