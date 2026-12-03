using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Reports.Layouts;

[Access(AccessKind.Authenticated)]
public sealed record DeleteReportLayoutCommand(Guid? ProjectId, string LayoutKey) : ICommand<bool>;

public sealed class DeleteReportLayoutCommandHandler(IWriteSession db, LayoutScope scope) : ICommandHandler<DeleteReportLayoutCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteReportLayoutCommand c, CancellationToken ct)
    {
        var owner = await scope.RequireAsync(c.ProjectId, ProjectRole.Write, ct);
        return await db.LayoutDeleteAsync(c.LayoutKey, owner.ProjectId, owner.OwnerUserId, ct) > 0 ? true : throw GetReportLayoutQueryHandler.NotFound();
    }
}
