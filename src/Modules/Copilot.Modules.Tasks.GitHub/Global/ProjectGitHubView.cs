namespace Copilot.Modules.Tasks.GitHub.Global;

public sealed record ProjectGitHubView(Guid? GlobalConnectionId, string Name, string Kind, string UserLogin, DateTimeOffset? UpdatedAt);
