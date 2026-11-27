using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Runs.Mcp;

/// <summary>MCP-04 `ask_agent`: a workspace agent (default the self-selecting expert) answers one question on the
/// harness's model (BYOK / Ollama), its tools and knowledge under governance; the answer comes back cited.</summary>
public sealed class AskAgentTool(IAgentEngine engine) : AIFunction
{
    public const string ToolName = "ask_agent";

    private static readonly JsonElement Schema = JsonDocument.Parse("""
        {"type":"object","required":["question"],"properties":{
          "question":{"type":"string","description":"The full question, with the context the agent needs"},
          "agent":{"type":"string","description":"Agent name of the workspace; default 'auto' (picks its own tools and knowledge)"}}}
        """).RootElement.Clone();

    public override string Name => ToolName;

    public override string Description =>
        "Ask a Copilot agent of this workspace. It runs on the workspace's model with its tools and internal knowledge base and " +
        "answers with sources [n]. Use it for questions about internal documents, policies and data.";

    public override JsonElement JsonSchema => Schema;

    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        var scope = arguments.Context?.TryGetValue(ProviderScope.Key, out var s) == true && s is ProviderScope p ? p : ProviderScope.Instance;
        var question = Text(arguments, "question");
        if (question.Length == 0) return Error("VALIDATION_FAILED", "question is required");
        var agent = Text(arguments, "agent") is { Length: > 0 } a ? a : "auto";
        var request = new RunRequest(agent, "mcp-ask:" + (scope.RunId ?? Guid.NewGuid().ToString()), [new ChatMessage(ChatRole.User, question)], [],
            scope.UserId?.ToString(), scope.WorkspaceId?.ToString());
        var answer = new StringBuilder();
        var tools = new JsonArray();
        await foreach (var e in engine.RunAsync(request, cancellationToken))
        {
            switch (e)
            {
                case TextDelta d: answer.Append(d.Delta); break;
                case ToolCallStarted t: tools.Add((JsonNode?)JsonValue.Create(t.Tool)); break;
                case RunFailed f: return Error(f.Code, f.Message);
                case RunSuspended: return Error("GOV_APPROVAL_REQUIRED", "The agent needs an approval for a side effect; ask in Copilot Chat instead");
            }
        }
        return new JsonObject { ["agent"] = agent, ["answer"] = answer.ToString(), ["tools_used"] = tools };
    }

    private static JsonObject Error(string code, string message) => new() { ["error"] = new JsonObject { ["code"] = code, ["message"] = message } };

    private static string Text(AIFunctionArguments a, string name) => a.TryGetValue(name, out var v) ? v switch
    {
        JsonElement { ValueKind: JsonValueKind.String } e => e.GetString() ?? "",
        string str => str,
        _ => "",
    } : "";
}
