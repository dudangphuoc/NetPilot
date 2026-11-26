using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.AI;

namespace Copilot.Maf.Sdk;

/// <summary>MEAI messages and updates on the runner wire, through MEAI's source-generated JSON metadata.</summary>
public static class MeaiJson
{
    private static readonly JsonTypeInfo<ChatMessage> Message = (JsonTypeInfo<ChatMessage>)AIJsonUtilities.DefaultOptions.GetTypeInfo(typeof(ChatMessage));
    private static readonly JsonTypeInfo<ChatResponseUpdate> Update = (JsonTypeInfo<ChatResponseUpdate>)AIJsonUtilities.DefaultOptions.GetTypeInfo(typeof(ChatResponseUpdate));

    public static string WriteMessages(IEnumerable<ChatMessage> messages) =>
        new JsonArray([.. messages.Select(m => JsonSerializer.SerializeToNode(ForWire(m), Message))]).ToJsonString();

    /// <summary>A copy without MAF's AgentRequestMessageSourceAttribution (no JSON metadata for it, C-25); the message
    /// MAF holds keeps it.</summary>
    private static ChatMessage ForWire(ChatMessage m)
    {
        if (m.AdditionalProperties?.ContainsKey(Microsoft.Agents.AI.AgentRequestMessageSourceAttribution.AdditionalPropertiesKey) != true) return m;
        var extra = new AdditionalPropertiesDictionary(m.AdditionalProperties.Where(p => p.Key != Microsoft.Agents.AI.AgentRequestMessageSourceAttribution.AdditionalPropertiesKey));
        return new ChatMessage(m.Role, m.Contents) { AuthorName = m.AuthorName, MessageId = m.MessageId, CreatedAt = m.CreatedAt, AdditionalProperties = extra.Count > 0 ? extra : null };
    }

    public static List<ChatMessage> ReadMessages(string json) =>
        string.IsNullOrEmpty(json) ? [] : [.. JsonNode.Parse(json)!.AsArray().Select(n => n.Deserialize(Message)!)];

    public static string WriteUpdate(ChatResponseUpdate update) => JsonSerializer.Serialize(update, Update);

    public static ChatResponseUpdate ReadUpdate(string json) => JsonSerializer.Deserialize(json, Update)!;
}
