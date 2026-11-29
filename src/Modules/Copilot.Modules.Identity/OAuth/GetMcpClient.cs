using Copilot.Cqrs;

namespace Copilot.Modules.Identity.OAuth;

[Access(AccessKind.Authenticated)]
public sealed record GetMcpClientQuery(string ClientId) : IQuery<McpOAuthClient>;

public sealed class GetMcpClientQueryHandler(McpOAuth oauth) : IQueryHandler<GetMcpClientQuery, McpOAuthClient>
{
    public ValueTask<McpOAuthClient> Handle(GetMcpClientQuery q, CancellationToken ct) =>
        ValueTask.FromResult(oauth.Client(q.ClientId) ?? throw new NotFoundException("OAUTH_CLIENT_UNKNOWN", "Unknown or tampered client_id"));
}
