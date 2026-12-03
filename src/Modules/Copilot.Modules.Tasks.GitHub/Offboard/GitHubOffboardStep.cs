using Copilot.Data;
using Copilot.Modules.Identity.Users;

namespace Copilot.Modules.Tasks.GitHub.Offboard;

public sealed class GitHubOffboardStep : IUserOffboardStep
{
    public Task RunAsync(Guid userId, OffboardPlan plan, IWriteSession db, CancellationToken ct) => db.OffboardDeleteUserTokensAsync(userId, ct);
}
