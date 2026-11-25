namespace Copilot.Harness;

/// <summary>Declares the assembly's module; key and layer must match modules.json (checked by CodeGate).</summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
public sealed class HarnessModuleAttribute(Type module, string key, ModuleLayer layer) : Attribute
{
    public Type Module { get; } = module;

    public string Key { get; } = key;

    public ModuleLayer Layer { get; } = layer;
}
