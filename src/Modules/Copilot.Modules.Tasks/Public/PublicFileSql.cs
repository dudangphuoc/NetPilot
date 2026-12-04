using Copilot.Data;

namespace Copilot.Modules.Tasks.Public;

public static partial class PublicFileSql
{
    [SqlQuery("Tasks/PublicFile.sql")]
    public static partial Task<Guid?> PublicFileAsync(this IReadSession db, string slug, Guid fileId, CancellationToken ct);
}
