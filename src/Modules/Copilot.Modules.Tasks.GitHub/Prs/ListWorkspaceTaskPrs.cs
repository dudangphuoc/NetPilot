using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.GitHub.Prs;

[RequiresPermission("tasks.read")]
public sealed record ListWorkspaceTaskPrsQuery(Guid WorkspaceId, string State, int Limit) : IQuery<List<TaskPrRow>>;

public sealed class ListWorkspaceTaskPrsQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ListWorkspaceTaskPrsQuery, List<TaskPrRow>>
{
    private static readonly string[] States = ["", "open", "closed", "merged"];

    public async ValueTask<List<TaskPrRow>> Handle(ListWorkspaceTaskPrsQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.GitHub, ct);
        var state = q.State.Trim().ToLowerInvariant();
        if (!States.Contains(state)) throw new ValidationException(new Dictionary<string, string> { ["state"] = "Empty or one of open, closed, merged" });
        return await db.ListWorkspacePrsAsync(q.WorkspaceId, state, q.Limit is > 0 and <= 500 ? q.Limit : 200, ct);
    }
}
