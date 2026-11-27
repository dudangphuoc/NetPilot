namespace Copilot.Modules.Identity.OAuth;

/// <summary>What a signed authorization code carries: who allowed which client into which workspace, with
/// PKCE.</summary>
public sealed record McpOAuthGrant(Guid UserId, Guid? WorkspaceId, string ClientId, string RedirectUri, string CodeChallenge, string Jti, DateTimeOffset Expires);
