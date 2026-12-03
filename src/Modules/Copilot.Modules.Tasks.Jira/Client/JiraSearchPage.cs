using System.Text.Json;

namespace Copilot.Modules.Tasks.Jira.Client;

public sealed record JiraSearchPage(IReadOnlyList<JsonElement> Issues, string? NextPageToken);
