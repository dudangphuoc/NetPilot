using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Reports.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.Layouts;

[Access(AccessKind.Authenticated)]
public sealed record SaveReportLayoutCommand(Guid? ProjectId, string? LayoutKey, string Name, string BodyJson, bool IsTemplate) : ICommand<LayoutRow>;

public sealed class SaveReportLayoutCommandHandler(IWriteSession db, LayoutScope scope, IClock clock) : ICommandHandler<SaveReportLayoutCommand, LayoutRow>
{
    public async ValueTask<LayoutRow> Handle(SaveReportLayoutCommand c, CancellationToken ct)
    {
        var owner = await scope.RequireAsync(c.ProjectId, ProjectRole.Write, ct);
        var name = LayoutRules.Name(c.Name);
        var body = LayoutValidator.Serialize(LayoutValidator.Parse(c.BodyJson));
        var key = string.IsNullOrWhiteSpace(c.LayoutKey) ? Ids.New().ToString("N") : c.LayoutKey.Trim();
        if (!string.IsNullOrWhiteSpace(c.LayoutKey) && await db.LayoutLatestAsync(key, owner.ProjectId, owner.OwnerUserId, ct) is null)
            throw GetReportLayoutQueryHandler.NotFound();
        await db.LayoutInsertAsync(Ids.New(), key, owner.ProjectId, owner.OwnerUserId, name, body, c.IsTemplate, owner.UserId, clock.UtcNow, ct);
        return await db.LayoutLatestAsync(key, owner.ProjectId, owner.OwnerUserId, ct) ?? throw GetReportLayoutQueryHandler.NotFound();
    }
}
