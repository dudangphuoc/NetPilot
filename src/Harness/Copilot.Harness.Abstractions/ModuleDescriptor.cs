namespace Copilot.Harness;

/// <summary>A module compiled into the host, as listed by the generated module table.</summary>
public sealed record ModuleDescriptor(string Key, ModuleLayer Layer, string Assembly);
