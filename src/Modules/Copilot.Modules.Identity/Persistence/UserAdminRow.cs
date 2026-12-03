namespace Copilot.Modules.Identity.Persistence;

public sealed record UserAdminRow(Guid Id, string Email, string Name, bool IsInstanceAdmin, bool AdminDashboard, DateTimeOffset CreatedAt, DateTimeOffset? DisabledAt,
    DateTimeOffset? LastSeenAt, int Workspaces, string Status, bool IntegrationsAdmin);
