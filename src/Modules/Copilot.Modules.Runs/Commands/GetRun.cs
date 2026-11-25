using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

/// <summary>A run with its events after AfterSeq (at most 1000 per call) and its approvals.</summary>
[Access(AccessKind.Authenticated)]
public sealed record GetRunQuery(string RunId, long AfterSeq = 0) : IQuery<RunDetail>;

/// <summary>Handles <see cref="GetRunQuery"/>.</summary>
public sealed class GetRunQueryHandler(IReadSession db, RunAccess access) : IQueryHandler<GetRunQuery, RunDetail>
{
    public async ValueTask<RunDetail> Handle(GetRunQuery q, CancellationToken ct)
    {
        var run = await access.RequireAsync(q.RunId, "run.read", ct);
        return new RunDetail(run, await db.ListEventsAsync(q.RunId, q.AfterSeq, ct), await db.ListApprovalsAsync(q.RunId, ct));
    }
}
