using Copilot.Data;
using Copilot.Modules.Tasks.Projects;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.Projects;

public sealed class LayoutDuplicateStep(IClock clock) : IProjectDuplicateStep
{
    public Task CopyAsync(Guid sourceProjectId, Guid targetProjectId, IWriteSession db, CancellationToken ct) =>
        db.LayoutDuplicateAsync(sourceProjectId, targetProjectId, clock.UtcNow, ct);
}
