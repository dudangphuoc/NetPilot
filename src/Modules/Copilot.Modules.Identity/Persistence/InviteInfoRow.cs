namespace Copilot.Modules.Identity.Persistence;

/// <summary>A usable invite with the workspace it opens (shown on the sign-up form).</summary>
public sealed record InviteInfoRow(string Code, Guid WorkspaceId, string WorkspaceName, string WorkspaceSlug, string Role);
