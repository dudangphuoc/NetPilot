namespace Copilot.Modules.Identity.Persistence;

public sealed record WorkspaceProfileRow(Guid WorkspaceId, string AssistantName, string CreatorName, string CreatorTitle, string About, string WebsiteUrl,
    string RepoUrl, string ContactEmail, bool ShowOnLanding, DateTimeOffset UpdatedAt);
