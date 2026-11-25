using Copilot.Cqrs;

namespace Copilot.Modules.Identity.Access;

/// <summary>Enforces [RequiresPermission] on the request's workspace before the handler runs.</summary>
public sealed class AuthorizationBehavior(WorkspaceAuthorizer authorizer) : IRequestBehavior
{
    public async ValueTask<object?> Handle(RequestContext context, Func<ValueTask<object?>> next, CancellationToken ct)
    {
        if (context.Permission is { } permission)
        {
            if (context.WorkspaceId is not { } workspaceId || workspaceId == Guid.Empty)
                throw new InvalidArgumentException("IAM_WORKSPACE_REQUIRED", $"{context.Name} needs a workspace_id");
            await authorizer.RequireAsync(workspaceId, permission, ct);
        }
        return await next();
    }
}
