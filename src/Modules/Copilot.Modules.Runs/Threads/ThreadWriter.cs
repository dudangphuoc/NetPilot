using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Runs.Threads;

/// <summary>When a thread's run finishes, stores the answer once under the user message it replies to; queues an
/// auto-compaction when the last model call filled the threshold of its context window (C-32).</summary>
public sealed class ThreadWriter(IServiceScopeFactory scopes, IClock clock, ContextWindows windows)
{
    public async Task OnRunFinishedAsync(RunCheckpoint run, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        if (await db.GetThreadRunAsync(run.RunId, ct) is not { } link || await db.AnswerExistsAsync(run.RunId, ct)) return;
        var answer = run.Messages.LastOrDefault(m => m.Role == ChatRole.Assistant && m.Text.Length > 0)?.Text ?? "";
        var answerId = Ids.New();
        await db.InsertMessageAsync(answerId, link.ThreadId, link.UserMessageId, "assistant", answer, run.RunId, clock.UtcNow, ct);
        await db.TouchThreadAsync(link.ThreadId, clock.UtcNow, ct);
        if (Guid.TryParse(run.UserId, out var userId) && await db.LastStepAsync(run.RunId, ct) is { } last
            && windows.ShouldCompact(last.Model, last.InputTokens + last.OutputTokens))
            await db.InsertCompactionAsync(Ids.New(), link.ThreadId, answerId, Guid.TryParse(run.WorkspaceId, out var ws) ? ws : null, userId, "auto", "",
                clock.UtcNow, ct);
    }
}
