using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Contracts.Plugin.V1;
using Microsoft.Extensions.AI;

namespace Copilot.Maf.Sdk.Runner;

/// <summary>A host tool as a runner agent sees it: declared from the host's schema, executed by the host once it
/// approved the call (CallHostTool); a host-side failure surfaces as an exception, as in-process.</summary>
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
