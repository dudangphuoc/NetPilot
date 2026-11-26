using Copilot.Modules.Runs.Persistence;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Runs.Threads;

/// <summary>Message tree helpers: the branch from the root to a message, as chat history (the latest finished
/// compaction on the branch replaces the messages it covers, C-32).</summary>
public static class ThreadTree
{
    public const string SummaryHeader = "Summary of the earlier part of this conversation (older messages were compacted to save context):\n\n";

    /// <summary>History for a turn after leafId: [system summary] + branch messages after the compaction.</summary>
    public static List<ChatMessage> History(IReadOnlyList<MessageRow> messages, Guid? leafId, IReadOnlyList<CompactionRow> compactions) =>
        HistoryOf(Branch(messages, leafId), compactions).History;

    /// <summary>The branch split at its latest finished compaction: summary used, history to send.</summary>
    public static (CompactionRow? Used, List<ChatMessage> History, int Skipped) HistoryOf(List<MessageRow> branch, IReadOnlyList<CompactionRow> compactions)
    {
        var done = compactions.Where(c => c.Status == "done").ToList();
        for (var i = branch.Count - 1; i >= 0; i--)
        {
            if (done.LastOrDefault(c => c.UptoMessageId == branch[i].Id) is not { } used) continue;
            List<ChatMessage> history = [new(ChatRole.System, SummaryHeader + used.Summary), .. AsHistory(branch.Skip(i + 1))];
            return (used, history, i + 1);
        }
        return (null, [.. AsHistory(branch)], 0);
    }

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
