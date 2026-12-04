using System.Text.Json;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraIssue(string Id, string Key, string ProjectKey, string ProjectName, DateTimeOffset Created, DateTimeOffset Updated,
    string StatusCategory, JiraPerson? Assignee, JiraPerson? Reporter, IReadOnlyDictionary<string, string?> Fields)
{
    public JiraJournal? Journal { get; init; }

    public IReadOnlyList<JiraAttachment> Attachments { get; init; } = [];

    public string? ParentId { get; init; }

    public JsonElement? DescriptionAdf { get; init; }
}
