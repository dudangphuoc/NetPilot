namespace Copilot.Harness;

/// <summary>A tool implemented by the caller; only its declaration reaches the model.</summary>
public sealed record ClientToolSpec(string Name, string Description, string JsonSchema);
