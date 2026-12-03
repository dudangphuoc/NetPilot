namespace Copilot.Modules.Tasks.GitHub.Login;

public sealed record TaskGitHubLoginPolled(string Status, string Login)
{
    public const string Pending = "pending";
    public const string Connected = "connected";
    public const string Expired = "expired";
    public const string Denied = "denied";
}
