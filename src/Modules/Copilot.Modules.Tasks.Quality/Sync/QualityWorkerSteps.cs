using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Quality.Metrics;
using Copilot.Modules.Tasks.Quality.Persistence;
using Copilot.Modules.Tasks.Quality.Snapshots;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Quality.Sync;

public sealed class QualityWorkerSteps(IServiceScopeFactory scopes, IClock clock, ILogger<QualityWorkerSteps> log)
{
    public async Task<bool> RunNextAsync(CancellationToken ct)
    {
        var (now, lease) = (clock.UtcNow, Ids.New());
        var ids = await UseAsync<TaskPolicies, Guid[]>(policies => policies.ListEnabledWorkspacesAsync(TaskFeatures.Quality, ct));
        if (ids.Length == 0) return false;
        var claimed = await UseAsync<IWriteSession, Guid?>(async db =>
        {
            await db.EnsureSchedulesAsync(ids, now, ct);
            return await db.ClaimScheduleAsync(ids, now, lease, ct);
        });
        if (claimed is not { } workspaceId) return false;
        string? error = null;
        try { await RefreshAsync(workspaceId, now, ct); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "tasks quality refresh of workspace {Workspace} failed", workspaceId);
            error = Describe(e);
        }
        var next = now + (error is null ? TimeSpan.FromDays(1) : TimeSpan.FromHours(1));
        await UseAsync<IWriteSession, bool>(async db =>
        {
            await db.ReleaseScheduleAsync(workspaceId, lease, next, clock.UtcNow, error, CancellationToken.None);
            return true;
        });
        return true;
    }

    private async Task RefreshAsync(Guid workspaceId, DateTimeOffset now, CancellationToken ct)
    {
        var month = QualityMonths.Of(now);
        await SendAsync(new ComputeTaskQualityCommand(workspaceId, month.AddMonths(-1)), ct);
        await SendAsync(new ComputeTaskQualityCommand(workspaceId, month), ct);
        await SendAsync(new DeleteTaskQualityCommand(workspaceId, month.AddMonths(-QualityMonths.RetainedMonths)), ct);
    }

    private async Task SendAsync<T>(ICommand<T> command, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentUser>().AsSystem();
        await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, ct);
    }

    private async Task<T> UseAsync<TSession, T>(Func<TSession, Task<T>> body) where TSession : notnull
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<TSession>());
    }

    private static string Describe(Exception e)
    {
        var text = e is AppException app ? $"{app.Reason}: {app.Message}" : e.Message;
        return text.Length > 1000 ? text[..1000] : text;
    }
}
