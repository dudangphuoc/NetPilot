using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Runs.Threads;

/// <summary>Queue a compaction of the branch ending at MessageId (default: the latest message) with optional extra
/// instructions; the worker summarises it and later turns on that branch send the summary (C-32).</summary>
[Access(AccessKind.Authenticated)]
public sealed record CompactThreadCommand(Guid ThreadId, Guid? MessageId, string Instructions) : ICommand<Guid>;

/// <summary>Handles <see cref="CompactThreadCommand"/>.</summary>
public sealed class CompactThreadCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, ThreadAccess threads) : ICommandHandler<CompactThreadCommand, Guid>
{
    public async ValueTask<Guid> Handle(CompactThreadCommand c, CancellationToken ct)
    {
        if (c.Instructions.Length > 2000) throw new ValidationException(new Dictionary<string, string> { ["instructions"] = "at most 2000 characters" });
        var thread = await threads.RequireOwnAsync(c.ThreadId, ct);
        var messages = await db.ListMessagesAsync(c.ThreadId, ct);
        var leaf = c.MessageId ?? messages.LastOrDefault()?.Id;
        if (leaf is not { } upto || messages.All(m => m.Id != upto)) throw new NotFoundException("THREAD_MESSAGE_NOT_FOUND", "message_id is not in this thread");
        var (_, history, _) = ThreadTree.HistoryOf(ThreadTree.Branch(messages, upto), await db.ListCompactionsAsync(c.ThreadId, ct));
        if (history.Count(m => m.Role != Microsoft.Extensions.AI.ChatRole.System) < 2)
            throw new InvalidArgumentException("COMPACTION_NOTHING", "Nothing new to compact on this branch");
        var id = Ids.New();
        var inserted = await db.InsertCompactionAsync(id, c.ThreadId, upto, thread.WorkspaceId, user.RequireUser(), "manual", c.Instructions.Trim(), clock.UtcNow, ct);
        return inserted == 1 ? id : throw new ConflictException("COMPACTION_RUNNING", "This conversation is already being compacted");
    }
}
