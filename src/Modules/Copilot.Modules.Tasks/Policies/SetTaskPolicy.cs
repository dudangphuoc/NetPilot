using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Tasks.Policies;

[RequiresPermission("tasks.admin")]
public sealed record SetTaskPolicyCommand(Guid WorkspaceId, string Feature, bool Enabled, string Settings) : ICommand<bool>;

public sealed class SetTaskPolicyCommandHandler(ICurrentUser user, TaskPolicies policies) : ICommandHandler<SetTaskPolicyCommand, bool>
{
    public async ValueTask<bool> Handle(SetTaskPolicyCommand c, CancellationToken ct)
    {
        await policies.SetAsync(c.WorkspaceId, c.Feature.Trim(), c.Enabled, c.Settings, user.UserId, ct);
        return true;
    }
}
