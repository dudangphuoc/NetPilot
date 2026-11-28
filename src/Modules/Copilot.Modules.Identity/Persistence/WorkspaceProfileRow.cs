namespace Copilot.Modules.Identity.Persistence;

/// <summary>Who the assistant of a workspace is and who made it (C-48).</summary>
public sealed record WorkspaceProfileRow(Guid WorkspaceId, string AssistantName, string CreatorName, string CreatorTitle, string About, string WebsiteUrl,
    string RepoUrl, string ContactEmail, bool ShowOnLanding, DateTimeOffset UpdatedAt);
