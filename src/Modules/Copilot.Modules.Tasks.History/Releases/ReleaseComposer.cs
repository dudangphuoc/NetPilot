using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tasks.History.Releases;

public sealed partial class ReleaseComposer(IChatClient chat, string suffix)
{
    private const int MaxLine = 600, MaxData = 60_000;

    public const string Prompt = """
        You are writing the release notes of a software release for a team history site. Use only the data below: merged pull
        requests, tasks changed in the release range, decisions recorded in that range and the notes typed by the user. Group
        the changes by theme (features, fixes, other), mention task keys and pull requests as repo#number, list the decisions
        with one line each, and keep the user's notes. Write in the language of the user's notes and tasks. Answer with
        Markdown only, starting with one "# " heading that contains the version. Do not invent anything that is not in the data.
        """;

    public async Task<string> ComposeAsync(ReleaseCollection data, string version, string notes, string instructions, ProviderScope scope, CancellationToken ct)
    {
        var prompt = new StringBuilder(Prompt);
        if (instructions.Length > 0) prompt.Append("\nExtra instructions from the user: ").Append(instructions).Append('\n');
        prompt.Append("\nVERSION: ").Append(version).Append('\n').Append(Data(data, notes));
        if (suffix.Length > 0) prompt.Append('\n').Append(suffix);
        var options = scope.ApplyTo(new ChatOptions { Temperature = 0.2f, MaxOutputTokens = 4_000, AdditionalProperties = new() { ["reasoning_effort"] = "none" } });
        var response = await chat.GetResponseAsync([new ChatMessage(ChatRole.User, prompt.ToString())], options, ct);
        var markdown = Think().Replace(response.Text, "").Trim();
        return markdown.Length > 0 ? markdown : throw new UnavailableException("TASKS_RELEASE_DRAFT_EMPTY", "The model returned an empty release draft");
    }

    public static string Data(ReleaseCollection data, string notes)
    {
        var text = new StringBuilder();
        text.Append("RANGE: ").Append(data.From?.ToString("u", CultureInfo.InvariantCulture) ?? "beginning").Append(" → ")
            .Append(data.To.ToString("u", CultureInfo.InvariantCulture)).Append('\n');
        if (data.PreviousVersion is { } previous) text.Append("PREVIOUS VERSION: ").Append(previous).Append('\n');
        text.Append("\nMERGED PULL REQUESTS:\n");
        foreach (var pr in data.PullRequests) Line(text, $"{pr.Repo}#{pr.Number} {pr.Title} (by {pr.AuthorLogin}) {pr.Url}");
        text.Append("\nTASKS:\n");
        foreach (var task in data.Tasks) Line(text, $"{task.Key}: {task.Body}");
        text.Append("\nDECISIONS:\n");
        foreach (var decision in data.Decisions) Line(text, decision.Body);
        text.Append("\nUSER NOTES:\n").Append(notes.Length > 0 ? notes : "(none)").Append('\n');
        return text.Length > MaxData ? text.ToString(0, MaxData) + "\n[…]" : text.ToString();
    }

    private static void Line(StringBuilder text, string line)
    {
        var flat = line.ReplaceLineEndings(" ");
        text.Append("- ").Append(flat.Length > MaxLine ? flat[..MaxLine] + " […]" : flat).Append('\n');
    }

    [GeneratedRegex(@"<think>[\s\S]*?</think>")]
    private static partial Regex Think();
}
