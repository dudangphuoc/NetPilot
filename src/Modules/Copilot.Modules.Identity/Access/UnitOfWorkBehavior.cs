using Copilot.Cqrs;
using Copilot.Data;

namespace Copilot.Modules.Identity.Access;

/// <summary>Commands run in one transaction; nested commands join the outermost one; IAfterCommit work runs after
/// commit.</summary>
public sealed class UnitOfWorkBehavior(IWriteSession session, AfterCommitQueue afterCommit) : IRequestBehavior
{
    public async ValueTask<object?> Handle(RequestContext context, Func<ValueTask<object?>> next, CancellationToken ct)
    {
        if (!context.IsCommand || session.InTransaction) return await next();
        await session.BeginAsync(ct);
        try
        {
            var result = await next();
            await session.CommitAsync(ct);
            await afterCommit.RunAsync(ct);
            return result;
        }
        catch
        {
            afterCommit.Clear();
            await session.RollbackAsync(ct);
            throw;
        }
    }
}
