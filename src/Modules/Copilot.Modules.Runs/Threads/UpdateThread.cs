using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Runs.Threads;

/// <summary>Rename, pin/unpin or delete (soft) one of the caller's threads.</summary>
[Access(AccessKind.Authenticated)]
public sealed record UpdateThreadCommand(Guid ThreadId, string? Title, bool? Pinned, bool Delete) : ICommand<bool>;

/// <summary>Handles <see cref="UpdateThreadCommand"/>.</summary>
public sealed class UpdateThreadCommandHandler(IWriteSession db, IClock clock, ICurrentUser user) : ICommandHandler<UpdateThreadCommand, bool>
{
    public async ValueTask<bool> Handle(UpdateThreadCommand c, CancellationToken ct)
    {
        if (c.Title is { } t && t.Trim().Length is 0 or > 200) throw new ValidationException(new Dictionary<string, string> { ["title"] = "1–200 characters" });
        return await db.UpdateThreadAsync(c.ThreadId, user.RequireUser(), c.Title?.Trim(), c.Pinned, c.Delete, clock.UtcNow, ct) == 1
            ? true
            : throw new NotFoundException("THREAD_NOT_FOUND", "No such thread");
    }
}
