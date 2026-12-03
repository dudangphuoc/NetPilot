using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Tasks.Extensibility;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tasks.History.Releases;

public sealed partial class ReleaseComposer(IChatClient chat, string suffix)
{
    private const int MaxLine = 1_500, MaxData = 60_000;

    public async Task<string> ComposeAsync(string kind, ReleaseCollection data, ReleaseSources sources, string version, string notes, string instructions,
        ProviderScope scope, CancellationToken ct)
    {
        var prompt = new StringBuilder(ReleaseDocumentPrompts.For(kind));
        if (instructions.Length > 0) prompt.Append("\nExtra instructions from the user: ").Append(instructions).Append('\n');
        prompt.Append("\nVERSION: ").Append(version).Append('\n').Append(UntrustedContent.Tag("release_data", Data(data, sources, notes)));
        if (suffix.Length > 0) prompt.Append('\n').Append(suffix);
        var options = scope.ApplyTo(new ChatOptions { Temperature = 0.2f, MaxOutputTokens = 4_000, AdditionalProperties = new() { ["reasoning_effort"] = "none" } });
        var response = await chat.GetResponseAsync([new ChatMessage(ChatRole.User, prompt.ToString())], options, ct);
        var markdown = Think().Replace(response.Text, "").Trim();
        return markdown.Length > 0 ? markdown : throw new UnavailableException("TASKS_RELEASE_DRAFT_EMPTY", "The model returned an empty release draft");
    }

    public static string Data(ReleaseCollection data, ReleaseSources sources, string notes)
    {
        var text = new StringBuilder();
        text.Append("RANGE: ").Append(data.From?.ToString("u", CultureInfo.InvariantCulture) ?? "beginning").Append(" → ")
            .Append(data.To.ToString("u", CultureInfo.InvariantCulture)).Append('\n');
        if (data.PreviousVersion is { } previous) text.Append("PREVIOUS VERSION: ").Append(previous).Append('\n');
        text.Append("\nMERGED PULL REQUESTS:\n");
        foreach (var pr in data.PullRequests) Line(text, $"{pr.Repo}#{pr.Number} {pr.Title} (by {pr.AuthorLogin}) {pr.Url}");
        text.Append("\nTASKS:\n");
        var details = sources.Items.ToDictionary(i => i.ItemId);
        foreach (var task in data.Tasks) Line(text, TaskLine(task.Key, task.Body, details.GetValueOrDefault(task.ItemId), sources.Jira.GetValueOrDefault(task.ItemId)));
        text.Append("\nHISTORY ENTRIES:\n");
        foreach (var decision in data.Decisions) Line(text, decision.Body);
        text.Append("\nPROJECT KNOWLEDGE:\n");
        foreach (var passage in sources.Knowledge) Line(text, passage);
        text.Append("\nUSER NOTES:\n").Append(notes.Length > 0 ? notes : "(none)").Append('\n');
        return text.Length > MaxData ? text.ToString(0, MaxData) + "\n[…]" : text.ToString();
    }

    private static string TaskLine(string key, string change, ReleaseItemDetailRow? detail, ReleaseJiraLinkRow? jira)
    {
        var line = new StringBuilder(key).Append(": ").Append(change);
        if (detail is { }) line.Append(" | title: ").Append(detail.Title);
        if (detail is { Description.Length: > 0 }) line.Append(" | description: ").Append(detail.Description);
        if (detail is { WorklogNotes.Length: > 0 }) line.Append(" | worklog: ").Append(detail.WorklogNotes);
        if (jira is { }) line.Append(" | jira: ").Append(jira.JiraKey).Append(jira.JiraStatus.Length > 0 ? $" ({jira.JiraStatus})" : "");
        return line.ToString();
    }

    private static void Line(StringBuilder text, string line)
    {
        var flat = line.ReplaceLineEndings(" ");
        text.Append("- ").Append(flat.Length > MaxLine ? flat[..MaxLine] + " […]" : flat).Append('\n');
    }

    [GeneratedRegex(@"<think>[\s\S]*?</think>")]
    private static partial Regex Think();
}
