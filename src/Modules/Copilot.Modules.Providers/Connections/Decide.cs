using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Providers.Connections;

/// <summary>Ask the decision model directly (Admin Dashboard / Playground) with the caller's BYOK scope.</summary>
[Access(AccessKind.Authenticated)]
public sealed record DecideQuery(Guid? WorkspaceId, DecisionRequest Request) : IQuery<DecisionResult>;

/// <summary>Handles <see cref="DecideQuery"/>.</summary>
public sealed class DecideQueryHandler(IDecisionService decisions, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<DecideQuery, DecisionResult>
{
    public async ValueTask<DecisionResult> Handle(DecideQuery q, CancellationToken ct)
    {
        if (q.WorkspaceId is { } ws) await auth.RequireAsync(ws, "workspace.read", ct);
        return await decisions.DecideAsync(new ProviderScope(q.WorkspaceId, user.UserId), q.Request, null, ct);
    }
}
