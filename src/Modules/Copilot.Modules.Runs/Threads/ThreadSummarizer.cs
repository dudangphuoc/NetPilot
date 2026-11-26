using System.Text;
using System.Text.RegularExpressions;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Runs.Threads;

/// <summary>Writes a compaction summary with the requester's model (BYOK): previous summary + later messages. Suffix
/// (Chat:CompactionSuffix, default "/no_think") stops thinking models spending the budget.</summary>
public sealed partial class ThreadSummarizer(IChatClient chat, string suffix)
{
    private const int MaxMessage = 6_000, MaxTranscript = 48_000;

    public const string Prompt = """
        You are compacting a chat so it fits the model's context window. Write a concise but complete summary of the
        conversation below so the assistant can continue without the original messages. Keep: the user's goals,
        constraints and preferences; questions asked and the answers or decisions given; facts, numbers, names, dates,
        file names and links; open questions and what the user asked last. Use the language of the conversation, short
        headings and bullet points. Do not add anything that was not said. Answer with the summary only.
        """;

    public async Task<(string Summary, long InputTokens, long OutputTokens, string Model)> SummarizeAsync(string? previous, IReadOnlyList<MessageRow> messages,
        string instructions, ProviderScope scope, CancellationToken ct)
    {
        var prompt = new StringBuilder(Prompt);
        if (instructions.Length > 0) prompt.Append("\nExtra instructions from the user: ").Append(instructions).Append('\n');
        prompt.Append("\nCONVERSATION:\n").Append(Transcript(previous, messages));
        if (suffix.Length > 0) prompt.Append('\n').Append(suffix);
        var options = scope.ApplyTo(new ChatOptions { Temperature = 0.2f, MaxOutputTokens = 2_000, AdditionalProperties = new() { ["reasoning_effort"] = "none" } });
        var response = await chat.GetResponseAsync([new ChatMessage(ChatRole.User, prompt.ToString())], options, ct);
        var summary = Think().Replace(response.Text, "").Trim();
        if (summary.Length == 0) throw new InvalidOperationException("The model returned an empty summary");
        return (summary, response.Usage?.InputTokenCount ?? 0, response.Usage?.OutputTokenCount ?? 0, response.ModelId ?? "");
    }

    /// <summary>Previous summary, then the messages (each capped); the oldest are dropped past the total cap.</summary>
    public static string Transcript(string? previous, IReadOnlyList<MessageRow> messages)
    {
        var lines = messages.Where(m => m.Text.Length > 0)
            .Select(m => $"{(m.Role == "assistant" ? "Assistant" : "User")}: {(m.Text.Length > MaxMessage ? m.Text[..MaxMessage] + " […]" : m.Text)}").ToList();
        var kept = new List<string>();
        var total = previous?.Length ?? 0;
        for (var i = lines.Count - 1; i >= 0 && total + lines[i].Length <= MaxTranscript; i--) { kept.Insert(0, lines[i]); total += lines[i].Length; }
        var text = new StringBuilder();
        if (previous is { Length: > 0 }) text.Append("[Summary of the part before]\n").Append(previous).Append("\n\n");
        if (kept.Count < lines.Count) text.Append($"[{lines.Count - kept.Count} older messages omitted]\n\n");
        return text.Append(string.Join("\n\n", kept)).ToString();
    }

    [GeneratedRegex(@"<think>[\s\S]*?</think>")]
    private static partial Regex Think();
}
