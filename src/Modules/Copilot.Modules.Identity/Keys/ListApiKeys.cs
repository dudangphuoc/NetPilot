using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Keys;

/// <summary>The caller's API keys (hint only, never the token).</summary>
[Access(AccessKind.Authenticated)]
public sealed record ListApiKeysQuery : IQuery<List<ApiKeyRow>>;

/// <summary>Handles <see cref="ListApiKeysQuery"/>.</summary>
public sealed class ListApiKeysQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListApiKeysQuery, List<ApiKeyRow>>
{
    public async ValueTask<List<ApiKeyRow>> Handle(ListApiKeysQuery q, CancellationToken ct) => await db.ListApiKeysAsync(user.RequireUser(), ct);
}
