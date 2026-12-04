using Copilot.Data;

namespace Copilot.Modules.Tasks.Templates;

public static partial class TemplatesSql
{
    [SqlQuery("Tasks/TemplateKeyTaken.sql")]
    public static partial Task<bool> TemplateKeyTakenAsync(this IReadSession db, string key, CancellationToken ct);

    [SqlQuery("Tasks/UserTemplateInsert.sql")]
    public static partial Task UserTemplateInsertAsync(this IWriteSession db, Guid id, Guid ownerUserId, string name, Guid sourceProjectId,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks/UserTemplateDelete.sql")]
    public static partial Task UserTemplateDeleteAsync(this IWriteSession db, Guid id, Guid ownerUserId, CancellationToken ct);

    [SqlQuery("Tasks/UserTemplateGet.sql")]
    public static partial Task<UserTemplateRow?> UserTemplateGetAsync(this IReadSession db, Guid id, Guid ownerUserId, CancellationToken ct);

    [SqlQuery("Tasks/UserTemplateList.sql")]
    public static partial Task<List<UserTemplateListRow>> UserTemplateListAsync(this IReadSession db, Guid ownerUserId, CancellationToken ct);
}
