using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Characters of one model request by part (system prompt, compaction summary, tool schemas, messages); with
/// the provider's input token count the Chatbox splits the context window the way Claude's context view does.</summary>
public readonly record struct ContextSize(long System, long Summary, long Tools, long Messages)
{
    public static ContextSize Of(IReadOnlyList<ChatMessage> messages, IList<AITool>? tools)
    {
        long system = 0, summary = 0, chat = 0;
        var firstSystem = true;
        foreach (var m in messages)
        {
            if (m.Role == ChatRole.System)
            {
                if (firstSystem) system += m.Text.Length;
                else summary += m.Text.Length;
                firstSystem = false;
                continue;
            }
            chat += Measure(m);
        }
        long schema = 0;
        foreach (var t in tools ?? [])
            schema += t.Name.Length + t.Description.Length + (t is AIFunctionDeclaration f ? f.JsonSchema.GetRawText().Length : 0);
        return new(system, summary, schema, chat);
    }

    private static long Measure(ChatMessage m)
    {
        long n = 0;
        foreach (var c in m.Contents)
            n += c switch
            {
                TextContent text => text.Text.Length,
                FunctionCallContent call => call.Name.Length + (call.Arguments?.Sum(a => a.Key.Length + (a.Value?.ToString()?.Length ?? 0)) ?? 0),
                FunctionResultContent result => result.Result?.ToString()?.Length ?? 0,
                _ => 0,
            };
        return n;
    }
}
