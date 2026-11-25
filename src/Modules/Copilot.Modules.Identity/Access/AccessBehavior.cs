using Copilot.Cqrs;

namespace Copilot.Modules.Identity.Access;

/// <summary>Enforces the request's declared access kind ([Access] / [RequiresPermission]) before anything else
/// runs.</summary>
public sealed class AccessBehavior(ICurrentUser user) : IRequestBehavior
{
    public ValueTask<object?> Handle(RequestContext context, Func<ValueTask<object?>> next, CancellationToken ct)
    {
        switch (context.Access)
        {
            case "Anonymous":
                break;
            case "Internal":
                if (!user.IsSystem) throw new ForbiddenException("IAM_INTERNAL_ONLY", $"{context.Name} is internal");
                break;
            case "InstanceAdmin":
                if (user.IsSystem) break;
                user.RequireUser();
                if (!user.IsInstanceAdmin) throw new ForbiddenException("IAM_INSTANCE_ADMIN_ONLY", "Instance administrators only");
                break;
            default:
                if (!user.IsSystem) user.RequireUser();
                break;
        }
        return next();
    }
}
