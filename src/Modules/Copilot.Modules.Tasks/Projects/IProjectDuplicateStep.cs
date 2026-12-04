using Copilot.Data;

namespace Copilot.Modules.Tasks.Projects;

public interface IProjectDuplicateStep
{
    bool CopiesConnection => false;

    Task CopyAsync(Guid sourceProjectId, Guid targetProjectId, IWriteSession db, CancellationToken ct);
}
