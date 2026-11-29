namespace Copilot.Modules.Providers.Connectors;

public sealed record GitHubLoginPolled(LoginStatus Status, Guid? ConnectionId, string Account);
