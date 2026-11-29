using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Contracts.Plugin.V1;
using Microsoft.Extensions.AI;

namespace Copilot.Maf.Sdk.Runner;

public sealed class HostFunction(IHostCalls host, string callToken, ToolDeclaration declaration) : AIFunction
{
    private readonly JsonElement _schema = JsonDocument.Parse(declaration.JsonSchema.Length > 0 ? declaration.JsonSchema : """{"type":"object"}""").RootElement.Clone();

    public override string Name => declaration.Name;

    public override string Description => declaration.Description;

    public override JsonElement JsonSchema => _schema;

    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        var args = new JsonObject();
        foreach (var (key, value) in arguments) args[key] = value switch
        {
            null => null,
            JsonElement e => JsonNode.Parse(e.GetRawText()),
            JsonNode n => n.DeepClone(),
            string s => s,
            bool b => b,
            int i => i,
            long l => l,
            double d => d,
            _ => value.ToString(),
        };
        var result = await host.CallToolAsync(new CallHostToolRequest { CallToken = callToken, Tool = declaration.Name, ArgsJson = args.ToJsonString() }, cancellationToken);
        if (result.IsError) throw new InvalidOperationException(result.ResultJson);
        return JsonDocument.Parse(result.ResultJson).RootElement.Clone();
    }
}
