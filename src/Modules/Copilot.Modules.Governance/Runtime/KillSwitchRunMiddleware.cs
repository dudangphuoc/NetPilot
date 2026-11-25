using Copilot.Harness;

namespace Copilot.Modules.Governance.Runtime;

/// <summary>Stops new runs (and resumes) while the instance or the run's workspace kill switch is on.</summary>
public sealed class KillSwitchRunMiddleware(GovernanceReader reader) : IRunMiddleware
{
    public async ValueTask<RunGate> BeforeRunAsync(RunCheckpoint run, CancellationToken cancellationToken)
    {
        var (_, kill) = await reader.ReadAsync(Guid.TryParse(run.WorkspaceId, out var ws) ? ws : null, cancellationToken);
        return kill.Instance || kill.Workspace ? new RunGate(false, "GOV_KILL_SWITCH", "Agents are stopped by a kill switch") : RunGate.Open;
    }
}
