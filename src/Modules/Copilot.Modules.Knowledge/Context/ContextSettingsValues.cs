namespace Copilot.Modules.Knowledge.Context;

public sealed record ContextSettingsValues(int SharedTokens, int WorkspaceTokens, int PersonalTokens, int McpTokens, int SummaryTokens, int StaleDays, int KeepVersions)
{
    public static readonly ContextSettingsValues Default = new(1200, 1200, 600, 1500, 300, 90, 5);
}
