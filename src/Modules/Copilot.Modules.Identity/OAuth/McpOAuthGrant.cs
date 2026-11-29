namespace Copilot.Modules.Identity.OAuth;

public sealed record McpOAuthGrant(Guid UserId, Guid? WorkspaceId, string ClientId, string RedirectUri, string CodeChallenge, string Jti, DateTimeOffset Expires);
