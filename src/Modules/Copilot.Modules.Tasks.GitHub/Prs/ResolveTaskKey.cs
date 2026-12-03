using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.GitHub.Prs;

[RequiresPermission("tasks.read")]
public sealed record ResolveTaskKeyQuery(Guid WorkspaceId, string Task) : IQuery<Guid>;

public sealed class ResolveTaskKeyQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ResolveTaskKeyQuery, Guid>
{
    public async ValueTask<Guid> Handle(ResolveTaskKeyQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.GitHub, ct);
        var text = q.Task.Trim();
        var found = Guid.TryParse(text, out var id)
            ? await db.ListItemRefsAsync(q.WorkspaceId, [id], ct)
            : await db.FindItemsByKeysAsync(q.WorkspaceId, [text.ToUpperInvariant()], ct);
        return found.Count == 1 ? found[0].Id : throw new NotFoundException("TASKS_ITEM_NOT_FOUND", $"No task {text} in this workspace");
    }
}
