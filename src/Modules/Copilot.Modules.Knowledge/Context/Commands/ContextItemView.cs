using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context.Commands;

public sealed record ContextItemView(ContextItemRow Item, string Uri)
{
    public static ContextItemView Of(ContextPackRow pack, ContextItemRow item) => new(item, ContextUri.Format(pack.Layer, pack.Name, item.Path));

    public int SummaryTokens => ContextTokens.Estimate($"- {Uri} [{Item.Kind}] {Item.Title} — {Item.Summary}");
}
