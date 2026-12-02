using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context.Commands;

[Access(AccessKind.Authenticated)]
public sealed record SaveContextItemCommand(Guid? Id, Guid? PackId, string Path, string Kind, string Title, string Summary, string Content)
    : ICommand<ContextItemView>;

public sealed class SaveContextItemCommandHandler(IWriteSession db, ICurrentUser user, WorkspaceAuthorizer auth, ContextItems items)
    : ICommandHandler<SaveContextItemCommand, ContextItemView>
{
    public async ValueTask<ContextItemView> Handle(SaveContextItemCommand c, CancellationToken ct)
    {
        var pack = await PackAsync(c, ct);
        var saved = await items.SaveAsync(db, new ContextItemInput(pack.Id, c.Id, c.Path, c.Kind, c.Title, c.Summary, c.Content, user.RequireUser()), ct);
        return ContextItemView.Of(pack, saved.Item);
    }

    private async Task<ContextPackRow> PackAsync(SaveContextItemCommand c, CancellationToken ct)
    {
        if (c.Id is not { } id) return await ContextAccess.WritableAsync(db, user, auth, c.PackId ?? throw ContextRules.Invalid("pack_id", "Required"), ct);
        var current = await db.ContextGetItemAsync(id, ct) ?? throw ContextRules.NotFound();
        var pack = await ContextAccess.WritableAsync(db, user, auth, current.PackId, ct);
        if (c.PackId is { } requested && requested != current.PackId) throw ContextRules.Invalid("pack_id", "An item never moves to another pack");
        return pack;
    }
}
