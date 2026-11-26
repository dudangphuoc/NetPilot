using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Evals.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Evals.Cases;

/// <summary>Remove an eval case from the suite.</summary>
[RequiresPermission("agent.write")]
public sealed record DeleteCaseCommand(Guid WorkspaceId, Guid CaseId) : ICommand<bool>;

/// <summary>Handles <see cref="DeleteCaseCommand"/>.</summary>
public sealed class DeleteCaseCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<DeleteCaseCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteCaseCommand c, CancellationToken ct) =>
        await db.DeleteCaseAsync(c.WorkspaceId, c.CaseId, clock.UtcNow, ct) == 1 ? true : throw new NotFoundException("EVAL_CASE_NOT_FOUND", "No such case");
}
