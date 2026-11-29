namespace Copilot.Harness;

public sealed class TemplateNode(TemplateNodeKind kind, string value)
{
    public TemplateNodeKind Kind { get; } = kind;

    public string Value { get; } = value;

    public List<TemplateNode> Children { get; init; } = [];

    public List<TemplateNode> Else { get; init; } = [];
}
