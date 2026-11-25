using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;
using Copilot.Modules.Runs.Recording;
using Copilot.Security;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Runs.Threads;

/// <summary>Answer a user message again: a new run whose answer is a sibling branch of the earlier ones.</summary>
[Access(AccessKind.Authenticated)]
public sealed record RegenerateCommand(Guid ThreadId, Guid UserMessageId, string? Agent = null) : ICommand<ChatStarted>;

/// <summary>Handles <see cref="RegenerateCommand"/>.</summary>
public sealed class RegenerateCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, ThreadAccess threads, IAfterCommit afterCommit, RunExecutor executor)
    : ICommandHandler<RegenerateCommand, ChatStarted>
{
    public async ValueTask<ChatStarted> Handle(RegenerateCommand c, CancellationToken ct)
    {
        var thread = await threads.RequireOwnAsync(c.ThreadId, ct);
        var messages = await db.ListMessagesAsync(c.ThreadId, ct);
        var question = messages.FirstOrDefault(m => m.Id == c.UserMessageId && m.Role == "user")
            ?? throw new NotFoundException("THREAD_MESSAGE_NOT_FOUND", "user_message_id is not a user message of this thread");
        var history = ThreadTree.AsHistory(ThreadTree.Branch(messages, question.Id)).ToList();
        var runId = Guid.CreateVersion7().ToString();
        await db.InsertThreadRunAsync(runId, c.ThreadId, question.Id, clock.UtcNow, ct);
        await db.TouchThreadAsync(c.ThreadId, clock.UtcNow, ct);
        var request = new RunRequest(c.Agent ?? thread.Agent, c.ThreadId.ToString(), history, [], user.RequireUser().ToString(), thread.WorkspaceId?.ToString(), runId);
        afterCommit.Enqueue("chat:" + runId, _ =>
        {
            executor.Start(request);
            return Task.CompletedTask;
        });
        return new ChatStarted(runId, c.ThreadId, question.Id);
    }
}
