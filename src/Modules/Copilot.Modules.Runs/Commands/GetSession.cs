using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

/// <summary>The session a run belongs to (FIX-17): every turn of its chat thread with the messages,
/// or the run alone.</summary>
[Access(AccessKind.Authenticated)]
public sealed record GetSessionQuery(string RunId) : IQuery<SessionDetail>;

/// <summary>Handles <see cref="GetSessionQuery"/>; access is checked on the run, the thread's other runs share
/// its owner.</summary>
public sealed class GetSessionQueryHandler(IReadSession db, RunAccess access) : IQueryHandler<GetSessionQuery, SessionDetail>
{
    public async ValueTask<SessionDetail> Handle(GetSessionQuery q, CancellationToken ct)
    {
        var run = await access.RequireAsync(q.RunId, "run.read", ct);
        if (await db.GetThreadRunAsync(q.RunId, ct) is not { } link) return new SessionDetail(null, [run], []);
        return new SessionDetail(link.ThreadId, await db.ListThreadRunsAsync(link.ThreadId, ct), await db.ListMessagesAsync(link.ThreadId, ct));
    }
}
