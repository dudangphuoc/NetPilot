using Copilot.Data;

namespace Copilot.Modules.Tasks.Public;

public static partial class PublicSql
{
    [SqlQuery("Tasks/PublicHiddenFields.sql")]
    public static partial Task<List<PublicHiddenFieldRow>> PublicHiddenFieldsAsync(this IReadSession db, Guid workspaceId, Guid projectId, CancellationToken ct);

    [SqlQuery("Tasks/PublicFieldHiddenSet.sql")]
    public static partial Task<int> PublicFieldHiddenSetAsync(this IWriteSession db, bool hidden, DateTimeOffset now, Guid workspaceId, Guid projectId,
        Guid fieldId, CancellationToken ct);
}
