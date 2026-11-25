namespace Copilot.Modules.Identity.Access;

/// <summary>Workspace roles and the permissions each grants (20/06 §3).</summary>
public static class Roles
{
    public const string Owner = "owner";
    public const string Admin = "admin";
    public const string Builder = "builder";
    public const string Approver = "approver";
    public const string Viewer = "viewer";

    public static readonly string[] All = [Owner, Admin, Builder, Approver, Viewer];

    private static readonly Dictionary<string, string[]> RoleGrants = new()
    {
        [Owner] = ["*"],
        [Admin] = ["workspace.manage", "embed.manage", "agent.write", "tool.write", "provider.write", "gov.write", "gov.approve", "run.read", "workspace.read"],
        [Builder] = ["agent.write", "tool.write", "run.read", "workspace.read"],
        [Approver] = ["gov.approve", "run.read", "workspace.read"],
        [Viewer] = ["run.read", "workspace.read"],
    };

    public static bool Grants(string role, string permission) =>
        RoleGrants.TryGetValue(role, out var perms) && (perms.Contains("*") || perms.Contains(permission));
}
