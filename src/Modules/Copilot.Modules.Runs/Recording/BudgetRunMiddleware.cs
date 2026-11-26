using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Runs.Recording;

/// <summary>Stops a run when its environment's daily token budget (C-33) is used up: input + output tokens of the
/// workspace's runs in that environment since 00:00 UTC.</summary>
public sealed class BudgetRunMiddleware(IServiceScopeFactory scopes, IRunEnvironments environments, IClock clock) : IRunMiddleware
{
    public async ValueTask<RunGate> BeforeRunAsync(RunCheckpoint run, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(run.WorkspaceId, out var ws)) return RunGate.Open;
        var env = await environments.GetAsync(ws, run.Environment, cancellationToken);
        if (env.DailyTokenBudget is not { } budget) return RunGate.Open;
        var today = new DateTimeOffset(clock.UtcNow.UtcDateTime.Date, TimeSpan.Zero);
        await using var scope = scopes.CreateAsyncScope();
        var used = await scope.ServiceProvider.GetRequiredService<IReadSession>().TokensSinceAsync(ws, run.Environment, today, cancellationToken);
        return used < budget ? RunGate.Open
            : new RunGate(false, "ENV_BUDGET_EXCEEDED", $"The {run.Environment} environment used its daily budget ({used:N0} / {budget:N0} tokens)");
    }
}
