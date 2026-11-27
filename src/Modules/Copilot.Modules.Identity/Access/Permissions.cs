namespace Copilot.Modules.Identity.Access;

/// <summary>Every permission a role can grant (C-42). "*" (owner) grants all. Data a person creates is always theirs to
/// see; these widen what they see or change in the workspace.</summary>
public static class Permissions
{
    public const string All = "*";

    public static readonly string[] Catalog =
    [
        "workspace.read", "dashboard.open", "run.read", "run.read.dev", "usage.read", "agent.write", "tool.write", "knowledge.manage",
        "provider.write", "gov.write", "gov.approve", "workspace.manage", "member.manage", "embed.manage", "workspace.admin",
    ];
}
