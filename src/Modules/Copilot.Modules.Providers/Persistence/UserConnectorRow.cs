namespace Copilot.Modules.Providers.Persistence;

/// <summary>The user's connector connection and its hint (the GitHub account).</summary>
public sealed record UserConnectorRow(Guid Id, string KeyHint);
