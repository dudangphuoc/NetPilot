using System.Text.Json;

namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraConflictPolicy
{
    public const string JiraWins = "jira_wins";
    public const string CopilotWins = "copilot_wins";
    public const string Manual = "manual";

    public static string Parse(string settings)
    {
        try
        {
            using var doc = JsonDocument.Parse(settings.Length == 0 ? "{}" : settings);
            return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("conflict", out var c)
                && c.ValueKind == JsonValueKind.String && c.GetString() is JiraWins or CopilotWins ? c.GetString()! : Manual;
        }
        catch (JsonException) { return Manual; }
    }
}
