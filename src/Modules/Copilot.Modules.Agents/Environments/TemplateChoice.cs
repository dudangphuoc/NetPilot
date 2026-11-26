namespace Copilot.Modules.Agents.Environments;

/// <summary>A workspace template with the versions an environment can pin.</summary>
public sealed record TemplateChoice(string Key, List<int> Versions);
