using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Identity.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Identity.Profile;

/// <summary>Puts the run user's profile into the checkpoint before the prompt is rendered ({{profile.name}},
/// {{profile.instructions}}…), so the snapshot carries it.</summary>
public sealed class ProfileRunMiddleware(IServiceScopeFactory scopes) : IRunMiddleware
{
    public async ValueTask<RunGate> BeforeRunAsync(RunCheckpoint run, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(run.UserId, out var id) || run.Profile.Count > 0) return RunGate.Open;
        await using var scope = scopes.CreateAsyncScope();
        if (await scope.ServiceProvider.GetRequiredService<IReadSession>().GetUserAsync(id, cancellationToken) is not { } u) return RunGate.Open;
        run.Profile["name"] = u.Name;
        run.Profile["language"] = u.Language;
        run.Profile["timezone"] = u.Timezone;
        run.Profile["job_title"] = u.JobTitle;
        run.Profile["instructions"] = u.Instructions;
        return RunGate.Open;
    }
}
