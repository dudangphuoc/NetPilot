using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Identity.OAuth;

/// <summary>The signed-in user allows an MCP client (consent page in Chat): returns the client's redirect URL with a
/// one-time code, or with error=access_denied when Allow is false.</summary>
[Access(AccessKind.Authenticated)]
public sealed record AuthorizeMcpClientCommand(string ClientId, string RedirectUri, string CodeChallenge, string State, Guid? WorkspaceId, bool Allow)
    : ICommand<string>;

/// <summary>Handles <see cref="AuthorizeMcpClientCommand"/>.</summary>
public sealed class AuthorizeMcpClientCommandHandler(McpOAuth oauth, ICurrentUser user, WorkspaceAuthorizer auth) : ICommandHandler<AuthorizeMcpClientCommand, string>
{
    public async ValueTask<string> Handle(AuthorizeMcpClientCommand c, CancellationToken ct)
    {
        var client = oauth.Client(c.ClientId) ?? throw new NotFoundException("OAUTH_CLIENT_UNKNOWN", "Unknown or tampered client_id");
        if (!client.RedirectUris.Contains(c.RedirectUri)) throw new ValidationException(new Dictionary<string, string> { ["redirect_uri"] = "Not registered by the client" });
        if (user.KeyWorkspaceId is not null) throw new ForbiddenException("IAM_KEY_SCOPED", "Sign in to allow a client");
        var state = c.State.Length > 0 ? "&state=" + Uri.EscapeDataString(c.State) : "";
        var join = c.RedirectUri.Contains('?') ? '&' : '?';
        if (!c.Allow) return $"{c.RedirectUri}{join}error=access_denied{state}";
        if (c.CodeChallenge.Length is < 43 or > 128) throw new ValidationException(new Dictionary<string, string> { ["code_challenge"] = "PKCE S256 required" });
        if (c.WorkspaceId is { } ws) await auth.RequireAsync(ws, "workspace.read", ct);
        var code = oauth.IssueCode(user.RequireUser(), c.WorkspaceId, c.ClientId, c.RedirectUri, c.CodeChallenge);
        return $"{c.RedirectUri}{join}code={Uri.EscapeDataString(code)}{state}";
    }
}
