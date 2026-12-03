using Copilot.Data;
using Copilot.Modules.Tasks.Reports.Persistence;

namespace Copilot.Modules.Tasks.Reports.Portfolio;

public static partial class LayoutPortfolioSql
{
    [SqlQuery("Tasks/LayoutPortfolioProjects.sql")]
    public static partial Task<List<LayoutPortfolioProjectRow>> LayoutPortfolioProjectsAsync(this IReadSession db, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks/LayoutPortfolioFields.sql")]
    public static partial Task<List<LayoutFieldRow>> LayoutPortfolioFieldsAsync(this IReadSession db, Guid userId, CancellationToken ct);

    [SqlQuery("Tasks/LayoutPortfolioItems.sql")]
    public static partial Task<List<LayoutPortfolioItemRow>> LayoutPortfolioItemsAsync(this IReadSession db, Guid userId, CancellationToken ct);
}
