using System.Text;
using System.Text.Json;

namespace Copilot.Modules.Tasks.GitHub.Api;

public static class GitHubJson
{
    public static string? Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public static DateTimeOffset? Time(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetDateTimeOffset().ToUniversalTime() : null;

    public static long? Long(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : null;

    public static bool? Bool(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : null;

    public static JsonElement Obj(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Object ? v : default;

    public static GitHubPull Pull(JsonElement p)
    {
        var merged = Time(p, "merged_at") is not null || Bool(p, "merged") == true;
        var state = merged ? "merged" : Str(p, "state") == "open" ? "open" : "closed";
        var head = Obj(p, "head");
        return new(Long(p, "id") ?? 0, (int)(Long(p, "number") ?? 0), Str(p, "title") ?? "", Str(p, "body") ?? "", Str(head, "ref") ?? "",
            Str(Obj(p, "base"), "ref") ?? "", Str(head, "sha") ?? "", state, Bool(p, "draft") ?? false, Bool(p, "mergeable"),
            Str(Obj(p, "user"), "login") ?? "", Str(p, "html_url") ?? "", Time(p, "updated_at") ?? DateTimeOffset.UnixEpoch, Time(p, "merged_at"),
            Time(p, "closed_at"), Str(Obj(p, "merged_by"), "login"));
    }

    public static GitHubReview? Review(JsonElement r)
    {
        var verdict = Str(r, "state")?.ToUpperInvariant() switch
        {
            "APPROVED" => "approve",
            "CHANGES_REQUESTED" => "changes",
            "COMMENTED" => "comment",
            _ => null,
        };
        if (verdict is null || Long(r, "id") is not { } id) return null;
        return new(id, Str(Obj(r, "user"), "login") ?? "github", verdict, Str(r, "body") ?? "", Str(r, "commit_id") ?? "",
            Time(r, "submitted_at") ?? DateTimeOffset.UnixEpoch);
    }

    public static string Checks(JsonElement runs)
    {
        if (runs.ValueKind != JsonValueKind.Array || runs.GetArrayLength() == 0) return "none";
        var pending = false;
        foreach (var run in runs.EnumerateArray())
        {
            if (Str(run, "status") != "completed") pending = true;
            else if (Str(run, "conclusion") is "failure" or "timed_out" or "cancelled" or "action_required" or "startup_failure") return "failure";
        }
        return pending ? "pending" : "success";
    }

    public static string Write(Action<Utf8JsonWriter> body)
    {
        using var buffer = new MemoryStream();
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            body(w);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }
}
