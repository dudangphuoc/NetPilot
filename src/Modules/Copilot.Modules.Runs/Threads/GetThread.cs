using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Threads;

/// <summary>One of the caller's threads with all its messages.</summary>
[Access(AccessKind.Authenticated)]
public sealed record GetThreadQuery(Guid ThreadId) : IQuery<ThreadDetail>;

/// <summary>Handles <see cref="GetThreadQuery"/>.</summary>
public sealed class GetThreadQueryHandler(IReadSession db, ThreadAccess access) : IQueryHandler<GetThreadQuery, ThreadDetail>
{
    public async ValueTask<ThreadDetail> Handle(GetThreadQuery q, CancellationToken ct) =>
        new(await access.RequireOwnAsync(q.ThreadId, ct), await db.ListMessagesAsync(q.ThreadId, ct));
}
