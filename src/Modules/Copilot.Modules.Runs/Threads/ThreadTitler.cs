using System.Text.RegularExpressions;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Runs.Threads;

/// <summary>After a thread's first answer, asks a cheap model (as the user, BYOK) for a short title and replaces the
/// first-message title once (Chat:ModelTitles; a rename by the user is never overwritten).</summary>
public sealed partial class ThreadTitler(IChatClient chat, IServiceScopeFactory scopes, ILogger<ThreadTitler> log, string suffix)
{
    public const string Prompt = """
        Write a title of at most 6 words for this conversation, in the language of the user's message. No quotes, no
        trailing punctuation, no emoji. Answer with the title only.
        """;

    public async Task TitleAsync(Guid threadId, string oldTitle, string question, string answer, ProviderScope scope, CancellationToken ct)
    {
        try
        {
            var text = $"{Prompt}\nUser: {Cut(question, 1500)}\nAssistant: {Cut(answer, 1500)}" + (suffix.Length > 0 ? "\n" + suffix : "");
            var options = (scope with { Tier = "cheap" }).ApplyTo(new ChatOptions
            {
                Temperature = 0.2f, MaxOutputTokens = 40, AdditionalProperties = new() { ["reasoning_effort"] = "none" },
            });
            var response = await chat.GetResponseAsync([new ChatMessage(ChatRole.User, text)], options, ct);
            if (Clean(response.Text) is not { Length: > 0 } title) return;
            await using var services = scopes.CreateAsyncScope();
            await services.ServiceProvider.GetRequiredService<IWriteSession>().AutoTitleAsync(threadId, title, oldTitle, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException) { log.LogInformation(e, "thread title for {Thread} skipped", threadId); }
    }

    /// <summary>First non-empty line without thinking tags, quotes or end punctuation, ≤ 60 characters.</summary>
    public static string Clean(string answer)
    {
        var line = Think().Replace(answer, "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
        line = line.Trim('"', '\'', '“', '”', '*', '#', ' ').TrimEnd('.', '!', '?', ':', '。');
        return line.Length <= 60 ? line : line[..57].TrimEnd() + "…";
    }

    private static string Cut(string s, int max) => s.Length <= max ? s : s[..max] + "…";

    [GeneratedRegex(@"<think>[\s\S]*?</think>")]
    private static partial Regex Think();
}
