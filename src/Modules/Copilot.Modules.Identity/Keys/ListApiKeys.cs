using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Keys;

[Access(AccessKind.Authenticated)]
public sealed record ListApiKeysQuery : IQuery<List<ApiKeyRow>>;

public sealed class ListApiKeysQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListApiKeysQuery, List<ApiKeyRow>>
{
    public async ValueTask<List<ApiKeyRow>> Handle(ListApiKeysQuery q, CancellationToken ct) => await db.ListApiKeysAsync(user.RequireUser(), ct);
}
