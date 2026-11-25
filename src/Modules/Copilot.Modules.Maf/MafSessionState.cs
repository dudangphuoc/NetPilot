using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Maf;

/// <summary>MAF 1.28 session built from Copilot's checkpoint (C-25): history + "_pendingApprovalRequests". Relies on
/// MAF's session layout — the maf_* scenarios fail if it changes.</summary>
public static class MafSessionState
{
    /// <summary>MAF 1.28 stamps AgentRequestMessageSourceAttribution into the AdditionalProperties of messages it is given;
    /// that type has no AOT JSON metadata, so it is removed before Copilot saves the checkpoint.</summary>
    public static void Scrub(IEnumerable<ChatMessage> messages)
    {
        foreach (var m in messages)
        {
            m.AdditionalProperties?.Remove(AgentRequestMessageSourceAttribution.AdditionalPropertiesKey);
            if (m.AdditionalProperties is { Count: 0 }) m.AdditionalProperties = null;
        }
    }

    public static async ValueTask<AgentSession> BuildAsync(AIAgent agent, IEnumerable<ChatMessage> history, IEnumerable<ToolApprovalRequestContent> answering,
        CancellationToken ct)
    {
        var messages = new JsonArray();
        foreach (var m in history) messages.Add(JsonSerializer.SerializeToNode(m, (System.Text.Json.Serialization.Metadata.JsonTypeInfo<ChatMessage>)AIJsonUtilities.DefaultOptions.GetTypeInfo(typeof(ChatMessage))));
        var pending = new JsonArray();
        foreach (var r in answering) pending.Add(JsonSerializer.SerializeToNode(r, (System.Text.Json.Serialization.Metadata.JsonTypeInfo<ToolApprovalRequestContent>)AIJsonUtilities.DefaultOptions.GetTypeInfo(typeof(ToolApprovalRequestContent))));
        var state = new JsonObject
        {
            ["stateBag"] = new JsonObject
            {
                ["_pendingApprovalRequests"] = pending,
                ["InMemoryChatHistoryProvider"] = new JsonObject { ["messages"] = messages },
            },
        };
        using var doc = JsonDocument.Parse(state.ToJsonString());
        return await agent.DeserializeSessionAsync(doc.RootElement.Clone(), cancellationToken: ct);
    }
}
