using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;
using Copilot.Modules.Runs.Recording;
using Copilot.Security;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Runs.Threads;

/// <summary>Answer a user message again (optionally with another model) as a sibling branch.</summary>
[Access(AccessKind.Authenticated)]
public sealed record RegenerateCommand(Guid ThreadId, Guid UserMessageId, string? Agent = null, string? Model = null) : ICommand<ChatStarted>;

/// <summary>Handles <see cref="RegenerateCommand"/>.</summary>
public sealed class RegenerateCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, ThreadAccess threads, Queue.RunQueue queue)
    : ICommandHandler<RegenerateCommand, ChatStarted>
{
    public async ValueTask<ChatStarted> Handle(RegenerateCommand c, CancellationToken ct)
    {
        var thread = await threads.RequireOwnAsync(c.ThreadId, ct);
        var messages = await db.ListMessagesAsync(c.ThreadId, ct);
        var question = messages.FirstOrDefault(m => m.Id == c.UserMessageId && m.Role == "user")
            ?? throw new NotFoundException("THREAD_MESSAGE_NOT_FOUND", "user_message_id is not a user message of this thread");
        var history = ThreadTree.History(messages, question.Id, await db.ListCompactionsAsync(c.ThreadId, ct));
        var runId = Guid.CreateVersion7().ToString();
        await db.InsertThreadRunAsync(runId, c.ThreadId, question.Id, clock.UtcNow, ct);
        await db.TouchThreadAsync(c.ThreadId, clock.UtcNow, ct);
        var request = new RunRequest(c.Agent ?? thread.Agent, c.ThreadId.ToString(), history, [], user.RequireUser().ToString(), thread.WorkspaceId?.ToString(), runId,
            StartChatCommandHandler.Model(c.Model?.Length > 120 ? throw new InvalidArgumentException("MODEL_INVALID", "model is too long") : c.Model));
        await queue.EnqueueAsync(request, ct);
        return new ChatStarted(runId, c.ThreadId, question.Id);
    }
}
