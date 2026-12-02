using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context.Commands;

[Access(AccessKind.Authenticated)]
public sealed record DeleteContextItemCommand(Guid Id) : ICommand<bool>;

public sealed class DeleteContextItemCommandHandler(IWriteSession db, ICurrentUser user, WorkspaceAuthorizer auth, ContextItems items)
    : ICommandHandler<DeleteContextItemCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteContextItemCommand c, CancellationToken ct)
    {
        var item = await db.ContextGetItemAsync(c.Id, ct) ?? throw ContextRules.NotFound();
        var pack = await ContextAccess.WritableAsync(db, user, auth, item.PackId, ct);
        return await items.DeleteAsync(db, pack.Id, item.Id, ct) ? true : throw ContextRules.NotFound();
    }
}
