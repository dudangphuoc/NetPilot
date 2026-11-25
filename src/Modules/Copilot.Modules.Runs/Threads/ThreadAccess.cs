using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Threads;

/// <summary>Threads are private to their user (others get THREAD_NOT_FOUND).</summary>
public sealed class ThreadAccess(IReadSession db, ICurrentUser user)
{
    public async Task<ThreadRow> RequireOwnAsync(Guid threadId, CancellationToken ct)
    {
        var thread = await db.GetThreadAsync(threadId, ct);
        return thread is not null && thread.UserId == user.RequireUser() ? thread : throw new NotFoundException("THREAD_NOT_FOUND", "No such thread");
    }
}
