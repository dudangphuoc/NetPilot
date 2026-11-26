using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Providers.Persistence;

namespace Copilot.Modules.Providers.Connectors;

/// <summary>Account connectors the caller can use and whether they are connected (only github_copilot, C-36).</summary>
[Access(AccessKind.Authenticated)]
public sealed record ListConnectorsQuery : IQuery<List<ConnectorInfo>>;

/// <summary>Handles <see cref="ListConnectorsQuery"/>.</summary>
public sealed class ListConnectorsQueryHandler(IReadSession db, ICurrentUser user, GitHubOptions options) : IQueryHandler<ListConnectorsQuery, List<ConnectorInfo>>
{
    public async ValueTask<List<ConnectorInfo>> Handle(ListConnectorsQuery q, CancellationToken ct)
    {
        var mine = await db.FindUserConnectorAsync(user.RequireUser(), ProviderType.GithubCopilot, ct);
        return [new("github_copilot", options.Available, mine?.Id, mine?.KeyHint ?? "")];
    }
}
