using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Runs.Threads;

/// <summary>👍 (1) or 👎 (-1) with an optional reason on an answer in one of the caller's threads; voting again
/// replaces the vote.</summary>
[Access(AccessKind.Authenticated)]
public sealed record RateMessageCommand(Guid MessageId, int Rating, string Reason) : ICommand<bool>;

/// <summary>Handles <see cref="RateMessageCommand"/>.</summary>
public sealed class RateMessageCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, ThreadAccess threads) : ICommandHandler<RateMessageCommand, bool>
{
    public async ValueTask<bool> Handle(RateMessageCommand c, CancellationToken ct)
    {
        if (c.Rating is not (1 or -1) || c.Reason.Length > 2000)
            throw new ValidationException(new Dictionary<string, string> { ["rating"] = "rating is 1 or -1; reason ≤ 2000 characters" });
        var message = await db.GetMessageAsync(c.MessageId, ct);
        if (message is null || message.Role != "assistant") throw new NotFoundException("THREAD_MESSAGE_NOT_FOUND", "No such answer");
        var thread = await threads.RequireOwnAsync(message.ThreadId, ct);
        await db.UpsertFeedbackAsync(c.MessageId, user.RequireUser(), thread.WorkspaceId, (short)c.Rating, c.Reason.Trim(), clock.UtcNow, ct);
        return true;
    }
}
