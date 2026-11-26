using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Runs.Threads;

/// <summary>When a thread's run finishes, stores the answer once under the user message it replies to; queues an
/// auto-compaction when the last model call filled the threshold of its context window (C-32).</summary>
public sealed class ThreadWriter(IServiceScopeFactory scopes, IClock clock, ContextWindows windows, ThreadTitler? titler = null)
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
        if (titler is not null && Guid.TryParse(run.UserId, out var owner) && await db.GetMessageAsync(link.UserMessageId, ct) is { ParentId: null } question
            && await db.GetThreadAsync(link.ThreadId, ct) is { } thread && thread.Title == ThreadTree.Title(question.Text) && answer.Length > 0)
            _ = titler.TitleAsync(link.ThreadId, thread.Title, question.Text, answer,
                new ProviderScope(Guid.TryParse(run.WorkspaceId, out var w) ? w : null, owner, ThreadId: link.ThreadId, Model: run.Model), CancellationToken.None);
        if (Guid.TryParse(run.UserId, out var userId) && await db.LastStepAsync(run.RunId, ct) is { } last
            && windows.ShouldCompact(last.Model, last.InputTokens + last.OutputTokens))
            await db.InsertCompactionAsync(Ids.New(), link.ThreadId, answerId, Guid.TryParse(run.WorkspaceId, out var ws) ? ws : null, userId, "auto", "",
                clock.UtcNow, ct);
    }
}
