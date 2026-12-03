using Copilot.Cqrs;
using Copilot.Data;

namespace Copilot.Modules.Identity.Access;

public sealed class UnitOfWorkBehavior(IWriteSession session, AfterCommitQueue afterCommit, AfterRollbackQueue afterRollback) : IRequestBehavior
{
    public async ValueTask<object?> Handle(RequestContext context, Func<ValueTask<object?>> next, CancellationToken ct)
    {
        if (!context.IsCommand || session.InTransaction) return await next();
        await session.BeginAsync(ct);
        try
        {
            var result = await next();
            await session.CommitAsync(ct);
            afterRollback.Clear();
            await afterCommit.RunAsync(ct);
            return result;
        }
        catch
        {
            afterCommit.Clear();
            try { await session.RollbackAsync(ct); }
            finally { await afterRollback.RunAsync(CancellationToken.None); }
            throw;
        }
    }
}
