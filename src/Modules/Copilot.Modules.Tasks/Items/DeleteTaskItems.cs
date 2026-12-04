using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Items;

[Access(AccessKind.Authenticated)]
public sealed record DeleteTaskItemsCommand(Guid ProjectId, IReadOnlyList<Guid> Ids) : ICommand<int>;

public sealed class DeleteTaskItemsCommandHandler(IWriteSession db, ICurrentUser user, ProjectAccess access, ItemRemover remover)
    : ICommandHandler<DeleteTaskItemsCommand, int>
{
    public const int MaxIds = 500;

    public async ValueTask<int> Handle(DeleteTaskItemsCommand c, CancellationToken ct)
    {
        if (c.Ids.Count is 0 or > MaxIds)
            throw new ValidationException(new Dictionary<string, string> { ["ids"] = $"1–{MaxIds} task ids" });
        var p = await access.RequireAsync(c.ProjectId, ProjectRole.Write, ct);
        var actor = user.UserId is { } u ? await db.FindPersonByUserAsync(p.WorkspaceId, u, ct) : null;
        var deleted = await remover.RemoveAsync(p.WorkspaceId, p.Id, [.. c.Ids.Distinct()], TaskSources.Copilot, actor, ct);
        return deleted.Count;
    }
}
