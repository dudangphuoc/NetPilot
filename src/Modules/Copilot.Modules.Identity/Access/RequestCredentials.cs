namespace Copilot.Modules.Identity.Access;

public sealed record RequestCredentials(string? Authorization, string? SessionCookie, bool SameOrigin);
