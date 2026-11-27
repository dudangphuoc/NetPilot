namespace Copilot.Modules.Identity.OAuth;

/// <summary>A dynamically registered MCP client (RFC 7591); it lives inside its signed client_id, nothing is
/// stored.</summary>
public sealed record McpOAuthClient(string Name, IReadOnlyList<string> RedirectUris);
