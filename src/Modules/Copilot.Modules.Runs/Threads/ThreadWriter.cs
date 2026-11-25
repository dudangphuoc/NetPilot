using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Runs.Threads;

/// <summary>When a thread's run finishes (first pass or after an approval resume), stores the answer as an assistant
/// message under the user message it replies to, once.</summary>
public sealed class ThreadWriter(IServiceScopeFactory scopes, IClock clock)
{
    public async Task OnRunFinishedAsync(RunCheckpoint run, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        if (await db.GetThreadRunAsync(run.RunId, ct) is not { } link || await db.AnswerExistsAsync(run.RunId, ct)) return;
        var answer = run.Messages.LastOrDefault(m => m.Role == ChatRole.Assistant && m.Text.Length > 0)?.Text ?? "";
        await db.InsertMessageAsync(Ids.New(), link.ThreadId, link.UserMessageId, "assistant", answer, run.RunId, clock.UtcNow, ct);
        await db.TouchThreadAsync(link.ThreadId, clock.UtcNow, ct);
    }
}
