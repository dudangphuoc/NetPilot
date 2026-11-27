using Copilot.Cqrs;
using Copilot.Data;

namespace Copilot.Modules.Identity.OAuth;

/// <summary>OAuth token request (MCP-07): a one-time code + PKCE verifier becomes a personal API key.</summary>
[Access(AccessKind.Anonymous)]
public sealed record ExchangeMcpCodeCommand(string Code, string Verifier, string ClientId, string RedirectUri) : ICommand<string>;

/// <summary>Handles <see cref="ExchangeMcpCodeCommand"/>.</summary>
public sealed class ExchangeMcpCodeCommandHandler(McpOAuth oauth, IWriteSession db) : ICommandHandler<ExchangeMcpCodeCommand, string>
{
    public async ValueTask<string> Handle(ExchangeMcpCodeCommand c, CancellationToken ct) =>
        await oauth.ExchangeAsync(db, c.Code, c.Verifier, c.ClientId, c.RedirectUri, ct);
}
