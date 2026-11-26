using Copilot.Maf.Sdk;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Contracts.Plugin.V1;
using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Maf.Remote;

/// <summary>What a runner may ask the host: a model call with the run's governed chat client, or a tool the run
/// already approved. Unknown or finished tokens get PLUGIN_TOKEN_INVALID.</summary>
public sealed class PluginHostCore(RunnerCallbacks callbacks)
{
    public async IAsyncEnumerable<string> CallModelAsync(CallHostModelRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        var call = callbacks.Find(request.CallToken) ?? throw new UnauthorizedAccessException("PLUGIN_TOKEN_INVALID");
        var options = new ChatOptions
        {
            Tools = [.. request.Tools.Select(t => (AITool)AIFunctionFactory.CreateDeclaration(t.Name, t.Description, ToolJson.ParseObject(t.JsonSchema)))],
        };
        if (request.OptionsJson.Length > 0 && JsonNode.Parse(request.OptionsJson) is JsonObject o)
        {
            options.Instructions = o["instructions"]?.GetValue<string>();
            options.ModelId = o["modelId"]?.GetValue<string>();
        }
        if (options.Tools.Count == 0) options.Tools = null;
        await foreach (var update in call.Chat.GetStreamingResponseAsync(MeaiJson.ReadMessages(request.MessagesJson), options, ct))
            yield return MeaiJson.WriteUpdate(update);
    }

    public async Task<CallHostToolResponse> CallToolAsync(CallHostToolRequest request, CancellationToken ct)
    {
        var call = callbacks.Find(request.CallToken) ?? throw new UnauthorizedAccessException("PLUGIN_TOKEN_INVALID");
        if (!call.Tools.TryGetValue(request.Tool, out var tool))
            return new CallHostToolResponse { ResultJson = ToolJson.Error("TOOL_NOT_FOUND", $"Tool '{request.Tool}' is not available to this run"), IsError = true };
        var args = new Dictionary<string, object?>();
        if (request.ArgsJson.Length > 0)
            foreach (var p in JsonDocument.Parse(request.ArgsJson).RootElement.EnumerateObject()) args[p.Name] = p.Value.Clone();
        try { return new CallHostToolResponse { ResultJson = ToolJson.Value(await tool.InvokeAsync(new AIFunctionArguments(args), ct)) }; }
        catch (Exception e) when (e is not OperationCanceledException) { return new CallHostToolResponse { ResultJson = ToolJson.Error("TOOL_FAILED", e.Message), IsError = true }; }
    }
}
