namespace Copilot.Modules.Identity.Persistence;

/// <summary>A workspace as instance admins see it (Admin Dashboard → Workspaces).</summary>
public sealed record WorkspaceAdminRow(Guid Id, string Slug, string Name, DateTimeOffset CreatedAt, int Members, string Owners);
