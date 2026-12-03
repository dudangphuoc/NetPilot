using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Access;

public static class ProjectRoles
{
    public const string Owner = "owner";
    public const string Admin = "admin";
    public const string Write = "write";
    public const string Read = "read";

    public static ProjectRole? Parse(string? role) => role switch
    {
        Owner => ProjectRole.Owner,
        Admin => ProjectRole.Admin,
        Write => ProjectRole.Write,
        Read => ProjectRole.Read,
        _ => null,
    };

    public static string Name(ProjectRole role) => role switch
    {
        ProjectRole.Owner => Owner,
        ProjectRole.Admin => Admin,
        ProjectRole.Write => Write,
        _ => Read,
    };

    public static string WorkspaceRole(ProjectRole role) => role switch
    {
        ProjectRole.Owner => "owner",
        ProjectRole.Admin => "admin",
        ProjectRole.Write => "developer",
        _ => "viewer",
    };

    public static ProjectRole Grantable(string role) => Parse(role?.Trim().ToLowerInvariant()) is { } r and not ProjectRole.Owner ? r
        : throw new ValidationException(new Dictionary<string, string> { ["role"] = "One of admin, write, read; ownership moves with TransferProjectOwner" });
}
