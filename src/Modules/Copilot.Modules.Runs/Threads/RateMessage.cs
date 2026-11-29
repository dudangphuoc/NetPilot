using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Runs.Threads;

[Access(AccessKind.Authenticated)]
public sealed record RateMessageCommand(Guid MessageId, int Rating, string Reason) : ICommand<bool>;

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
