using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Runs.Queue;

/// <summary>Queue payloads: run requests source-generated, chat messages through MEAI's resolver.</summary>
[JsonSerializable(typeof(RunRequest))]
[JsonSerializable(typeof(ResumeRequest))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public sealed partial class QueueJson : JsonSerializerContext
{
    private static readonly JsonSerializerOptions Serializer = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        AllowOutOfOrderMetadataProperties = true,
        TypeInfoResolver = JsonTypeInfoResolver.Combine(new QueueJson(new JsonSerializerOptions()), AIJsonUtilities.DefaultOptions.TypeInfoResolver),
    };

    public static string Write(RunRequest r) => JsonSerializer.Serialize(r, (JsonTypeInfo<RunRequest>)Serializer.GetTypeInfo(typeof(RunRequest)));

    public static string Write(ResumeRequest r) => JsonSerializer.Serialize(r, (JsonTypeInfo<ResumeRequest>)Serializer.GetTypeInfo(typeof(ResumeRequest)));

    public static RunRequest ReadRun(string json) => JsonSerializer.Deserialize(json, (JsonTypeInfo<RunRequest>)Serializer.GetTypeInfo(typeof(RunRequest)))!;

    public static ResumeRequest ReadResume(string json) => JsonSerializer.Deserialize(json, (JsonTypeInfo<ResumeRequest>)Serializer.GetTypeInfo(typeof(ResumeRequest)))!;
}
