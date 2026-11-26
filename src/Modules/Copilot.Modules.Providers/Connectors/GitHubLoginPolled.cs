namespace Copilot.Modules.Providers.Connectors;

/// <summary>Where the sign-in stands; the connection once connected.</summary>
public sealed record GitHubLoginPolled(LoginStatus Status, Guid? ConnectionId, string Account);
