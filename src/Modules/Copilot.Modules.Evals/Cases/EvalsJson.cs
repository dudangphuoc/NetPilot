using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Copilot.Modules.Evals.Cases;

/// <summary>Source-generated JSON for criteria and results stored as jsonb.</summary>
[JsonSerializable(typeof(EvalCriteria))]
[JsonSerializable(typeof(CaseResult[]))]
[JsonSerializable(typeof(string[]))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public sealed partial class EvalsJson : JsonSerializerContext
{
    public static EvalsJson Relaxed { get; } = new(new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    public static EvalCriteria ParseCriteria(string json) => JsonSerializer.Deserialize(json, Relaxed.EvalCriteria) ?? new([], [], []);

    public static string Write(EvalCriteria c) => JsonSerializer.Serialize(c, Relaxed.EvalCriteria);

    public static string Write(CaseResult[] r) => JsonSerializer.Serialize(r, Relaxed.CaseResultArray);

    public static CaseResult[] ParseResults(string json) => JsonSerializer.Deserialize(json, Relaxed.CaseResultArray) ?? [];

    public static string[] ParseHistory(string json) => string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize(json, Relaxed.StringArray) ?? [];

    public static string Write(string[] history) => JsonSerializer.Serialize(history, Relaxed.StringArray);
}
