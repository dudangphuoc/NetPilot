namespace Copilot.Modules.Identity.Access;

/// <summary>What the channel extracted from the request: Authorization header, session cookie, and whether the
/// browser Origin (if any) matches the host.</summary>
public sealed record RequestCredentials(string? Authorization, string? SessionCookie, bool SameOrigin);
