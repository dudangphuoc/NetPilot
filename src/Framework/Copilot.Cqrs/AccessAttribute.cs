namespace Copilot.Cqrs;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AccessAttribute(AccessKind kind, string? permission = null) : Attribute
{
    public AccessKind Kind { get; } = kind;

    public string? Permission { get; } = permission;
}
