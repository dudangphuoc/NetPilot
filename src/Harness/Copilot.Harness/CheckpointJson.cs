using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Checkpoint (de)serialization: harness types source-generated, chat content via MEAI's resolver; "$type"
/// may come after other keys because Postgres jsonb reorders them.</summary>
[JsonSerializable(typeof(RunCheckpoint))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
public sealed partial class CheckpointJson : JsonSerializerContext
{
    public static JsonSerializerOptions SerializerOptions { get; } = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        AllowOutOfOrderMetadataProperties = true,
        TypeInfoResolver = JsonTypeInfoResolver.Combine(new CheckpointJson(new JsonSerializerOptions()), AIJsonUtilities.DefaultOptions.TypeInfoResolver),
    };

    public static string Serialize(RunCheckpoint run) =>
        JsonSerializer.Serialize(run, (JsonTypeInfo<RunCheckpoint>)SerializerOptions.GetTypeInfo(typeof(RunCheckpoint)));

    public static RunCheckpoint Deserialize(string json) =>
        JsonSerializer.Deserialize(json, (JsonTypeInfo<RunCheckpoint>)SerializerOptions.GetTypeInfo(typeof(RunCheckpoint)))!;
}
