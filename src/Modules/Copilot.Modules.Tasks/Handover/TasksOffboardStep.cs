using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Users;

namespace Copilot.Modules.Tasks.Handover;

public sealed class TasksOffboardStep(HandoverWork work, ICurrentUser user) : IUserOffboardStep
{
    public Task RunAsync(Guid userId, OffboardPlan plan, IWriteSession db, CancellationToken ct) => work.OffboardAsync(userId, plan, user.UserId, ct);
}
