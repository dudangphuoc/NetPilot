namespace Copilot.Modules.Knowledge.Context;

public static class ContextLayers
{
    public const string Shared = "shared", Workspace = "workspace", Personal = "personal";
    public static readonly string[] All = [Shared, Workspace, Personal];
}
