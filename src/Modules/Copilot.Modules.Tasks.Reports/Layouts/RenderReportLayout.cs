using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.Layouts;

[Access(AccessKind.Authenticated)]
public sealed record RenderReportLayoutQuery(Guid? ProjectId, string BodyJson, DateOnly? PeriodEnd, int PeriodDays, bool Preview) : IQuery<LayoutRendered>;

public sealed class RenderReportLayoutQueryHandler(LayoutScope scope, LayoutComposer composer, IClock clock)
    : IQueryHandler<RenderReportLayoutQuery, LayoutRendered>
{
    public async ValueTask<LayoutRendered> Handle(RenderReportLayoutQuery q, CancellationToken ct)
    {
        var owner = await scope.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        var body = LayoutValidator.Parse(q.BodyJson);
        var period = LayoutPeriod.Resolve(q.PeriodEnd, q.PeriodDays, clock.UtcNow);
        return (await composer.ComposeAsync(owner, body, period, q.Preview, owner.Project?.Name ?? "Overview", ct)).Rendered;
    }
}
