using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Fields;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Views;

[Access(AccessKind.Authenticated)]
public sealed record ListProjectItemsQuery(Guid ProjectId, Guid ViewId, int Page, ViewQuickFilter? Quick = null) : IQuery<ProjectItemsPage>;

public sealed class ListProjectItemsQueryHandler(IReadSession db, IClock clock, ICurrentUser user, ProjectAccess access)
    : IQueryHandler<ListProjectItemsQuery, ProjectItemsPage>
{
    private const int PageSize = 200;

    public async ValueTask<ProjectItemsPage> Handle(ListProjectItemsQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        var view = ProjectView.From(await ViewRules.RequireAsync(db, project, q.ViewId, ct));
        var fields = await ProjectFieldsReader.ListAsync(db, project, ct);
        var plan = ViewPlan.Of(view.Row.Layout, view.Config, fields);
        var f = ViewFilter.Parse(view.Config.Filter, [.. fields.Select(x => x.Field.Name)]);
        var quick = q.Quick ?? ViewQuickFilter.None;
        var page = Math.Max(q.Page, 0);
        var rows = await db.ListProjectItemsAsync(project.WorkspaceId, project.Id, plan.GroupKind, plan.GroupFieldId, plan.RoadmapIteration, plan.StartFieldId,
            plan.TargetFieldId, f.Statuses, f.Closed, f.Labels, f.AssigneeFilter, f.Me, user.UserId, f.Assignees, f.IterationFilter, f.CurrentIteration,
            DateOnly.FromDateTime(clock.UtcNow.UtcDateTime), f.Iterations, [.. f.Terms, .. quick.Terms], f.FieldGroups, f.FieldNames, f.FieldValues,
            ViewQuickFilter.Lower(quick.Statuses), ViewQuickFilter.Lower(quick.Labels), quick.AssigneeFilter, quick.Me, quick.AssigneeIds,
            ViewQuickFilter.Lower(quick.Priorities), ViewQuickFilter.Lower(quick.Types), quick.IterationFilter, quick.CurrentIteration, quick.IterationIds,
            quick.DueFrom, quick.DueTo, plan.Desc, plan.Sort, PageSize + 1, page * PageSize, ct);
        var more = rows.Count > PageSize;
        if (more) rows.RemoveAt(PageSize);
        return new(view, ViewGroups.Build(rows, plan, fields), more ? page + 1 : null);
    }
}
