using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Views;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Portfolio;

[Access(AccessKind.Authenticated)]
public sealed record ListPortfolioItemsQuery(IReadOnlyList<Guid> ProjectIds, string Assignee, string Status, string Health, DateTimeOffset? DueBefore,
    DateTimeOffset? DueAfter, string Search = "", string[]? Labels = null, string[]? Priorities = null, string[]? Types = null, bool CurrentIteration = false)
    : IQuery<List<PortfolioItemRow>>;

public sealed class ListPortfolioItemsQueryHandler(IReadSession db, ICurrentUser user, IClock clock) : IQueryHandler<ListPortfolioItemsQuery, List<PortfolioItemRow>>
{
    public const string Me = "me";

    public async ValueTask<List<PortfolioItemRow>> Handle(ListPortfolioItemsQuery q, CancellationToken ct)
    {
        var assignee = (q.Assignee ?? "").Trim();
        Guid? assigneeId = assignee.Length == 0 ? null
            : assignee == Me ? user.RequireUser()
            : Guid.TryParse(assignee, out var id) ? id
            : throw new ValidationException(new Dictionary<string, string> { ["assignee"] = "\"me\", a user id or empty" });
        var projects = await new PortfolioScope(db, user).ProjectsAsync(q.ProjectIds, ct);
        if (projects.Count == 0) return [];
        return await db.PortfolioItemsAsync(user.RequireUser(), [.. projects.Select(p => p.ProjectId)], assigneeId, (q.Status ?? "").Trim(),
            (q.Health ?? "").Trim(), q.DueBefore, q.DueAfter, new ViewQuickFilter(q.Search ?? "", [], [], false, [], [], [], false, [], null, null).Terms,
            ViewQuickFilter.Lower(q.Labels ?? []), ViewQuickFilter.Lower(q.Priorities ?? []), ViewQuickFilter.Lower(q.Types ?? []), q.CurrentIteration,
            DateOnly.FromDateTime(clock.UtcNow.UtcDateTime), ct);
    }
}
