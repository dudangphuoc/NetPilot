namespace Copilot.Harness;

/// <summary>A partial used by a run; Version 0 is the built-in default.</summary>
public sealed record TemplateUse(string Key, int Version, string Body);
