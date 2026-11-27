namespace Copilot.Modules.Identity.Access;

/// <summary>Built-in workspace roles (C-42); what each grants lives in iam.role_permissions (RoleMatrix), so instance
/// admins can change it and add roles.</summary>
public static class Roles
{
    public const string Owner = "owner";
    public const string Admin = "admin";
    public const string Developer = "developer";
    public const string Member = "member";
}
