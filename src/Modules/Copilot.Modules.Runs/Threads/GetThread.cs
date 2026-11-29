using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Threads;

[Access(AccessKind.Authenticated)]
public sealed record GetThreadQuery(Guid ThreadId) : IQuery<ThreadDetail>;

public sealed class GetThreadQueryHandler(IReadSession db, ThreadAccess access) : IQueryHandler<GetThreadQuery, ThreadDetail>
{
    public async ValueTask<ThreadDetail> Handle(GetThreadQuery q, CancellationToken ct) =>
        new(await access.RequireOwnAsync(q.ThreadId, ct), await db.ListMessagesAsync(q.ThreadId, ct));
}
