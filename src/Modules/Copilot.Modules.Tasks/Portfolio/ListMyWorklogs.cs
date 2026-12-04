using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Tasks.Portfolio;

[Access(AccessKind.Authenticated)]
public sealed record ListMyWorklogsQuery(DateTimeOffset? From, DateTimeOffset? To) : IQuery<List<MyWorklogRow>>;

public sealed class ListMyWorklogsQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListMyWorklogsQuery, List<MyWorklogRow>>
{
    public async ValueTask<List<MyWorklogRow>> Handle(ListMyWorklogsQuery q, CancellationToken ct)
    {
        if (q.From is not { } from || q.To is not { } to || to <= from || to - from > TimeSpan.FromDays(93))
            throw new ValidationException(new Dictionary<string, string> { ["to"] = "from and to are required, to after from, at most 93 days" });
        return await db.MyWorklogsAsync(user.RequireUser(), from, to, ct);
    }
}
