using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Copilot.Contracts.Plugin.V1;
using Microsoft.Extensions.AI;

namespace Copilot.Maf.Sdk.Runner;

/// <summary>The chat client a runner agent gets: every model call is made by the host with the run's BYOK, quota and
/// trace (CallHostModel); tool declarations, instructions and the model id travel with it.</summary>
public sealed class HostChatClient(IHostCalls host, string callToken) : IChatClient
{
    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        await GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = new CallHostModelRequest { CallToken = callToken, MessagesJson = MeaiJson.WriteMessages(messages) };
        foreach (var tool in options?.Tools?.OfType<AIFunctionDeclaration>() ?? [])
            request.Tools.Add(new ToolDeclaration { Name = tool.Name, Description = tool.Description, JsonSchema = tool.JsonSchema.GetRawText() });
        var o = new JsonObject();
        if (options?.Instructions is { } instructions) o["instructions"] = instructions;
        if (options?.ModelId is { } model) o["modelId"] = model;
        request.OptionsJson = o.ToJsonString();
        await foreach (var json in host.CallModelAsync(request, cancellationToken)) yield return MeaiJson.ReadUpdate(json);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }
}
