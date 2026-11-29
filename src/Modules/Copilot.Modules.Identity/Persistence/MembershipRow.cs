namespace Copilot.Modules.Identity.Persistence;

public sealed record MembershipRow(Guid WorkspaceId, string Slug, string Name, string Role);
