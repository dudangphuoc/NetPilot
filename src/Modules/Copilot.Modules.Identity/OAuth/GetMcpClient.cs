using Copilot.Cqrs;

namespace Copilot.Modules.Identity.OAuth;

/// <summary>Name and redirect URLs of a registered MCP client, for the consent page.</summary>
[Access(AccessKind.Authenticated)]
public sealed record GetMcpClientQuery(string ClientId) : IQuery<McpOAuthClient>;

/// <summary>Handles <see cref="GetMcpClientQuery"/>.</summary>
public sealed class GetMcpClientQueryHandler(McpOAuth oauth) : IQueryHandler<GetMcpClientQuery, McpOAuthClient>
{
    public ValueTask<McpOAuthClient> Handle(GetMcpClientQuery q, CancellationToken ct) =>
        ValueTask.FromResult(oauth.Client(q.ClientId) ?? throw new NotFoundException("OAUTH_CLIENT_UNKNOWN", "Unknown or tampered client_id"));
}
