using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Users;

/// <summary>Lets a user into DevTools or keeps them in Chat only (instance admins).</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record SetUserDevtoolsCommand(Guid UserId, bool Devtools) : ICommand<bool>;

/// <summary>Handles <see cref="SetUserDevtoolsCommand"/>.</summary>
public sealed class SetUserDevtoolsCommandHandler(IWriteSession db) : ICommandHandler<SetUserDevtoolsCommand, bool>
{
    public async ValueTask<bool> Handle(SetUserDevtoolsCommand c, CancellationToken ct)
    {
        if (await db.GetUserAsync(c.UserId, ct) is null) throw new NotFoundException("IAM_USER_NOT_FOUND", "No such user");
        await db.SetUserDevtoolsAsync(c.UserId, c.Devtools, ct);
        return true;
    }
}
