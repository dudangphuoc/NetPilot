using Copilot.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraTransactions(IServiceScopeFactory scopes)
{
    public async Task<T> WriteAsync<T>(Func<IServiceProvider, Task<T>> body, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        await db.BeginAsync(ct);
        try
        {
            var result = await body(scope.ServiceProvider);
            await db.CommitAsync(ct);
            return result;
        }
        catch
        {
            await db.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<T> ReadAsync<T>(Func<IReadSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IReadSession>());
    }

    public async Task<T> ScopeAsync<T>(Func<IServiceProvider, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider);
    }
}
