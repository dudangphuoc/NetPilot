using Copilot.Cqrs;
using Copilot.Data;

namespace Copilot.Modules.Identity.OAuth;

[Access(AccessKind.Anonymous)]
public sealed record ExchangeMcpCodeCommand(string Code, string Verifier, string ClientId, string RedirectUri) : ICommand<string>;

public sealed class ExchangeMcpCodeCommandHandler(McpOAuth oauth, IWriteSession db) : ICommandHandler<ExchangeMcpCodeCommand, string>
{
    public async ValueTask<string> Handle(ExchangeMcpCodeCommand c, CancellationToken ct) =>
        await oauth.ExchangeAsync(db, c.Code, c.Verifier, c.ClientId, c.RedirectUri, ct);
}
