using Copilot.Modules.Runs.Persistence;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Runs.Threads;

/// <summary>Message tree helpers: the branch from the root to a message, as chat history.</summary>
public static class ThreadTree
{
    public static List<MessageRow> Branch(IReadOnlyList<MessageRow> messages, Guid? leafId)
    {
        var byId = messages.ToDictionary(m => m.Id);
        var branch = new List<MessageRow>();
        for (var id = leafId; id is { } current && byId.TryGetValue(current, out var m); id = m.ParentId) branch.Add(m);
        branch.Reverse();
        return branch;
    }

    public static IEnumerable<ChatMessage> AsHistory(IEnumerable<MessageRow> branch) =>
        branch.Where(m => m.Text.Length > 0).Select(m => new ChatMessage(m.Role == "assistant" ? ChatRole.Assistant : ChatRole.User, m.Text));

    public static string Title(string text)
    {
        var line = text.ReplaceLineEndings(" ").Trim();
        return line.Length <= 60 ? line : line[..57].TrimEnd() + "…";
    }
}
