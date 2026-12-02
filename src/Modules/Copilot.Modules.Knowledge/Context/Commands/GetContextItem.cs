using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context.Commands;

[Access(AccessKind.Authenticated)]
public sealed record GetContextItemQuery(Guid Id, int Version) : IQuery<ContextItemView>;

public sealed class GetContextItemQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth) : IQueryHandler<GetContextItemQuery, ContextItemView>
{
    public async ValueTask<ContextItemView> Handle(GetContextItemQuery q, CancellationToken ct)
    {
        var item = await db.ContextGetItemAsync(q.Id, ct) ?? throw ContextRules.NotFound();
        var pack = await ContextAccess.ReadableAsync(db, user, auth, item.PackId, ct);
        if (q.Version <= 0) return ContextItemView.Of(pack, item);
        var version = await db.ContextGetVersionAsync(item.Id, q.Version, ct) ?? throw ContextRules.NotFound();
        return ContextItemView.Of(pack, item with
        {
            Version = version.Version, Kind = version.Kind, Title = version.Title, Summary = version.Summary, Content = version.Content,
            ContentSha256 = version.ContentSha256, UpdatedAt = version.CreatedAt,
        });
    }
}
