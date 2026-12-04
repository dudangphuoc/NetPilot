using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Tasks.Reports.SprintReports;

[Access(AccessKind.Authenticated)]
public sealed record DeleteReportTemplateCommand(Guid Id) : ICommand<bool>;

public sealed class DeleteReportTemplateCommandHandler(IWriteSession db, ICurrentUser user) : ICommandHandler<DeleteReportTemplateCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteReportTemplateCommand c, CancellationToken ct) =>
        await db.ReportTemplateDeleteAsync(c.Id, user.RequireUser(), ct) == 1
            ? true
            : throw new NotFoundException("TASKS_REPORT_TEMPLATE_NOT_FOUND", "No such report template");
}
