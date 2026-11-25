namespace Copilot.Harness;

/// <summary>A parsed template node; If/Each keep their body in Children and the {{else}} part in Else.</summary>
public sealed class TemplateNode(TemplateNodeKind kind, string value)
{
    public TemplateNodeKind Kind { get; } = kind;

    public string Value { get; } = value;

    public List<TemplateNode> Children { get; init; } = [];

    public List<TemplateNode> Else { get; init; } = [];
}
