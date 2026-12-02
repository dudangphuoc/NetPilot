namespace Copilot.Modules.Knowledge.Context.Run;

public sealed record ContextPick(IReadOnlyList<string> Lines, IReadOnlyList<Guid> Ids)
{
    public static readonly ContextPick None = new([], []);
}
