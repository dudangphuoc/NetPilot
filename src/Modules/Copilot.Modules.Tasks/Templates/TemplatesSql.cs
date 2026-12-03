using Copilot.Data;

namespace Copilot.Modules.Tasks.Templates;

public static partial class TemplatesSql
{
    [SqlQuery("Tasks/TemplateKeyTaken.sql")]
    public static partial Task<bool> TemplateKeyTakenAsync(this IReadSession db, string key, CancellationToken ct);
}
