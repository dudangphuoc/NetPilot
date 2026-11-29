using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

[Access(AccessKind.Authenticated)]
public sealed record GetRunQuery(string RunId, long AfterSeq = 0) : IQuery<RunDetail>;

public sealed class GetRunQueryHandler(IReadSession db, RunAccess access) : IQueryHandler<GetRunQuery, RunDetail>
{
    public async ValueTask<RunDetail> Handle(GetRunQuery q, CancellationToken ct)
    {
        var run = await access.RequireAsync(q.RunId, "run.read", ct);
        return new RunDetail(run, await db.ListEventsAsync(q.RunId, q.AfterSeq, ct), await db.ListApprovalsAsync(q.RunId, ct));
    }
}
