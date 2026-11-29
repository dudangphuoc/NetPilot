using Copilot.Modules.Providers.Runtime;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

public static partial class ProviderScenarios
{
    private static async Task<string?> ThinkTags()
    {
        string[] chunks = ["<thi", "nk>\nlet me ", "add</th", "ink>\n\n2 + 2", " = 4"];
        var client = new ThinkTagChatClient(new ChunkedChatClient(chunks));
        var updates = new List<ChatResponseUpdate>();
        await foreach (var u in client.GetStreamingResponseAsync([new ChatMessage(ChatRole.User, "2+2?")])) updates.Add(u);
        var answer = string.Concat(updates.Select(u => u.Text));
        var reasoning = string.Concat(updates.SelectMany(u => u.Contents).OfType<TextReasoningContent>().Select(r => r.Text));
        var whole = await client.GetResponseAsync([new ChatMessage(ChatRole.User, "2+2?")]);
        return Expect(answer == "2 + 2 = 4", $"stream answer '{answer}'")
            ?? Expect(reasoning == "\nlet me add", $"reasoning '{reasoning}'")
            ?? Expect(whole.Text == "2 + 2 = 4", $"response '{whole.Text}'");
    }

    private sealed class ChunkedChatClient(string[] chunks) : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, string.Concat(chunks))));

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            foreach (var c in chunks) { await Task.Yield(); yield return new ChatResponseUpdate(ChatRole.Assistant, c); }
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() { }
    }
}
