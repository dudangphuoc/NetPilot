namespace Copilot.Modules.Identity.OAuth;

public sealed record McpOAuthClient(string Name, IReadOnlyList<string> RedirectUris);
