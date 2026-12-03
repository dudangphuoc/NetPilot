using System.Text.Json;

namespace Copilot.Modules.Tasks.Jira.Client;

public static class JiraErrors
{
    private const int MaxLength = 300;

    public static string Summary(string body)
    {
        if (body.Length == 0) return "";
        try
        {
            using var doc = JsonDocument.Parse(body);
            List<string> parts = [];
            if (doc.RootElement.TryGetProperty("errorMessages", out var messages) && messages.ValueKind == JsonValueKind.Array)
                parts.AddRange(messages.EnumerateArray().Select(m => m.GetString() ?? ""));
            if (doc.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                parts.AddRange(errors.EnumerateObject().Select(e => $"{e.Name}: {e.Value.GetString()}"));
            return Cut(string.Join("; ", parts.Where(p => p.Length > 0)));
        }
        catch (JsonException) { return ""; }
    }

    public static string Cut(string text) => text.Length <= MaxLength ? text : text[..MaxLength];
}
