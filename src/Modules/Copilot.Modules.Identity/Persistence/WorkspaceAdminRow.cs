namespace Copilot.Modules.Identity.Persistence;

public sealed record WorkspaceAdminRow(Guid Id, string Slug, string Name, DateTimeOffset CreatedAt, int Members, string Owners);
