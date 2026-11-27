namespace Copilot.Modules.Identity.Persistence;

/// <summary>A user as instance admins see them (Admin Dashboard → Users).</summary>
public sealed record UserAdminRow(Guid Id, string Email, string Name, bool IsInstanceAdmin, bool AdminDashboard, DateTimeOffset CreatedAt, DateTimeOffset? DisabledAt,
    DateTimeOffset? LastSeenAt, int Workspaces);
