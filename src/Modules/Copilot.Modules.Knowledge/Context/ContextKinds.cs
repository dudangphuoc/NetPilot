namespace Copilot.Modules.Knowledge.Context;

public static class ContextKinds
{
    public const string Skill = "skill", Agent = "agent", Hook = "hook", Style = "style", Tool = "tool", Rule = "rule", Doc = "doc";
    public static readonly string[] All = [Skill, Agent, Hook, Style, Tool, Rule, Doc];
}
