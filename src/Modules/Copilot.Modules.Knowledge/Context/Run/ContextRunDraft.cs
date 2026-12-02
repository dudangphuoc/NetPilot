namespace Copilot.Modules.Knowledge.Context.Run;

public sealed class ContextRunDraft
{
    public List<string> Blocks { get; } = [];
    public List<string> Attached { get; } = [];
    public List<Guid> Used { get; } = [];
}
