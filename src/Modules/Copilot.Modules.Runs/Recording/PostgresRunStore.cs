using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Runs.Recording;

/// <summary>IRunStore on runs.runs (checkpoint jsonb + listing columns). Load continues Seq after the last stored
/// event so a resume never overwrites events written after the last checkpoint.</summary>
public sealed class PostgresRunStore(IServiceScopeFactory scopes, IClock clock) : IRunStore
{
    public async ValueTask SaveAsync(RunCheckpoint c, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().UpsertRunAsync(c.RunId, Parse(c.WorkspaceId), Parse(c.UserId), c.ThreadId, c.Agent,
            c.AgentVersion, c.Status, CheckpointJson.Serialize(c), c.InputTokens, c.OutputTokens, c.CostMicros, c.Environment, clock.UtcNow, cancellationToken);
    }

    public async ValueTask<RunCheckpoint?> LoadAsync(string runId, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IReadSession>();
        var json = await db.LoadCheckpointAsync(runId, cancellationToken);
        if (json is null) return null;
        var run = CheckpointJson.Deserialize(json);
        run.Seq = Math.Max(run.Seq, await db.MaxEventSeqAsync(runId, cancellationToken));
        return run;
    }

    private static Guid? Parse(string? id) => Guid.TryParse(id, out var g) ? g : null;
}
