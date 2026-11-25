using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.Decisions;

/// <summary>Built-in tool `decide` (04 §11.3): the agent asks a typed choice question and gets the decision model's
/// answer + confidence. No heuristic: a failure goes back to the model as a tool error.</summary>
public sealed class DecideTool(IDecisionService decisions) : AIFunction
{
    private static readonly JsonElement Schema = JsonDocument.Parse("""
        {"type":"object","required":["state","question","options"],"properties":{
          "state":{"type":"string","description":"Facts the decision is about"},
          "question":{"type":"string","description":"What to decide"},
          "options":{"type":"array","minItems":1,"items":{"type":"object","required":["key"],"properties":{
            "key":{"type":"string"},"description":{"type":"string"}}}}}}
        """).RootElement.Clone();

    public override string Name => "decide";

    public override string Description => "Pick exactly one option for a question with the decision model; returns choice and confidence (0–1).";

    public override JsonElement JsonSchema => Schema;

    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        var scope = arguments.Context?.TryGetValue(ProviderScope.Key, out var s) == true && s is ProviderScope p ? p : ProviderScope.Instance;
        var question = new DecisionQuestion("answer", DecisionKind.Choice, Text(arguments, "question"), Options(arguments));
        try
        {
            var result = await decisions.DecideAsync(scope, new DecisionRequest(Text(arguments, "state"), [question]), null, cancellationToken);
            var answer = result.Answers["answer"];
            return new JsonObject { ["choice"] = answer.Choice, ["confidence"] = answer.Confidence, ["decided_by"] = result.DecidedBy };
        }
        catch (ProviderException e)
        {
            return new JsonObject { ["error"] = new JsonObject { ["code"] = e.Code, ["message"] = e.Message } };
        }
    }

    private static string Text(AIFunctionArguments a, string name) => a.TryGetValue(name, out var v) ? v switch
    {
        JsonElement { ValueKind: JsonValueKind.String } e => e.GetString() ?? "",
        string str => str,
        _ => v?.ToString() ?? "",
    } : "";

    private static List<DecisionOption> Options(AIFunctionArguments a)
    {
        if (!a.TryGetValue("options", out var v) || v is not JsonElement { ValueKind: JsonValueKind.Array } array) return [];
        return [.. array.EnumerateArray().Select(o => o.ValueKind == JsonValueKind.String
            ? new DecisionOption(o.GetString()!, null)
            : new DecisionOption(o.GetProperty("key").GetString() ?? "", o.TryGetProperty("description", out var d) ? d.GetString() : null))];
    }
}
