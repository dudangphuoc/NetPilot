using Copilot.Data;

namespace Copilot.Modules.Identity.Users;

public interface IUserOffboardStep
{
    Task RunAsync(Guid userId, OffboardPlan plan, IWriteSession db, CancellationToken ct);
}
