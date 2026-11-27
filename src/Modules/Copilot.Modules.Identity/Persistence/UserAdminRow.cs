namespace Copilot.Modules.Identity.Persistence;

/// <summary>A user as instance admins see them (DevTools → Users).</summary>
public sealed record UserAdminRow(Guid Id, string Email, string Name, bool IsInstanceAdmin, bool Devtools, DateTimeOffset CreatedAt, DateTimeOffset? DisabledAt,
    DateTimeOffset? LastSeenAt, int Workspaces);
