namespace Copilot.Modules.Identity.Persistence;

public sealed record InviteInfoRow(string Code, Guid WorkspaceId, string WorkspaceName, string WorkspaceSlug, string Role);
