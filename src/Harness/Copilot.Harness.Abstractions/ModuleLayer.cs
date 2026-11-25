namespace Copilot.Harness;

/// <summary>Module layers, lowest first; dependencies point down or to declared same-layer modules.</summary>
public enum ModuleLayer
{
    Kernel = 0,
    Foundation = 1,
    Core = 2,
    Products = 3,
    Channels = 4,
}
