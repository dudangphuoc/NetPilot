namespace Copilot.Modules.Tasks.GitHub.Settings;

public sealed record WorkspaceGitHubSettings(string Mode, string? Token, string? TokenLogin, string? WebhookSecret, DateTimeOffset? UpdatedAt)
{
    public const string App = "app";
    public const string TokenMode = "token";

    public static readonly WorkspaceGitHubSettings Default = new(App, null, null, null, null);

    public bool UsesToken => Mode == TokenMode && Token is not null && TokenLogin is not null;

    public override string ToString() => $"WorkspaceGitHubSettings({Mode}, {TokenLogin}, sealed)";
}
