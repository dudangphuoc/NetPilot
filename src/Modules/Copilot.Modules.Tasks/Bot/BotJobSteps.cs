using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Tasks.Bot;

public sealed class BotJobSteps(IServiceScopeFactory scopes, IClock clock, BotRunner runner, ILogger<BotJobSteps> log)
{
    public async Task<bool> RunNextAsync(CancellationToken ct)
    {
        var lease = Ids.New();
        Persistence.BotJobClaimRow? job;
        await using (var claimScope = scopes.CreateAsyncScope())
            job = await claimScope.ServiceProvider.GetRequiredService<IWriteSession>().BotJobClaimAsync(clock.UtcNow, lease, ct);
        if (job is null) return false;
        try
        {
            Guid? botRun;
            await using (var scope = scopes.CreateAsyncScope())
            {
                scope.ServiceProvider.GetRequiredService<CurrentUser>().AsSystem();
                botRun = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new QueueBotJobCommand(job, lease), ct);
            }
            if (botRun is { } id) await runner.ExecuteAsync(job.WorkspaceId, id, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "bot job {Job} of project {Project} failed", job.Id, job.ProjectId);
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IWriteSession>().BotJobReleaseAsync(job.WorkspaceId, job.Id, lease,
                clock.UtcNow.AddMinutes(BotSchedule.MinIntervalMinutes), CancellationToken.None);
        }
        return true;
    }
}
