namespace Copilot.Modules.Identity.Access;

public static class Permissions
{
    public const string All = "*";

    public static readonly string[] Catalog =
    [
        "workspace.read", "dashboard.open", "run.read", "run.read.dev", "usage.read", "agent.write", "tool.write", "knowledge.manage",
        "provider.write", "gov.write", "gov.approve", "workspace.manage", "member.manage", "embed.manage", "workspace.admin",
        "tasks.read", "tasks.write", "tasks.admin", "tasks.merge", "tasks.quality.read",
    ];
}
