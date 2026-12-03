using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraFieldMap(TaskDirectory directory)
{
    public async Task<TaskItemDraft> DraftAsync(Guid workspaceId, Guid? projectId, JiraIssue issue, CancellationToken ct)
    {
        var v = issue.Fields;
        return new TaskItemDraft(workspaceId, v[JiraField.Title] ?? issue.Key)
        {
            Key = issue.Key, ProjectId = projectId, Description = v[JiraField.Description] ?? "", Status = v[JiraField.Status] ?? "To Do",
            StatusCategory = issue.StatusCategory, AssigneePersonId = await PersonAsync(workspaceId, issue.Assignee, ct),
            ReporterPersonId = await PersonAsync(workspaceId, issue.Reporter, ct), Priority = v[JiraField.Priority],
            DueAt = JiraValues.ParseDue(v[JiraField.Due]), EstimateSeconds = JiraValues.ParseEstimate(v[JiraField.Estimate]),
            StoryPoints = JiraValues.ParsePoints(v[JiraField.StoryPoints]), Labels = JiraValues.ParseLabels(v[JiraField.Labels]), At = issue.Created,
        };
    }

    public async Task<TaskItemFields> FieldsAsync(Guid workspaceId, JiraIssue issue, IReadOnlyCollection<string> fields, bool category,
        CancellationToken ct)
    {
        var v = issue.Fields;
        bool Has(string f) => fields.Contains(f);
        return new TaskItemFields
        {
            Title = Has(JiraField.Title) ? v[JiraField.Title] : null,
            Description = Has(JiraField.Description) ? v[JiraField.Description] ?? "" : null,
            Status = Has(JiraField.Status) ? v[JiraField.Status] : null,
            StatusCategory = Has(JiraField.Status) || category ? issue.StatusCategory : null,
            AssigneePersonId = Has(JiraField.Assignee) ? new(await PersonAsync(workspaceId, issue.Assignee, ct)) : null,
            Priority = Has(JiraField.Priority) ? new(v[JiraField.Priority]) : null,
            DueAt = Has(JiraField.Due) ? new(JiraValues.ParseDue(v[JiraField.Due])) : null,
            EstimateSeconds = Has(JiraField.Estimate) ? new(JiraValues.ParseEstimate(v[JiraField.Estimate])) : null,
            StoryPoints = Has(JiraField.StoryPoints) ? new(JiraValues.ParsePoints(v[JiraField.StoryPoints])) : null,
            Labels = Has(JiraField.Labels) ? JiraValues.ParseLabels(v[JiraField.Labels]) : null,
        };
    }

    public async Task<Dictionary<string, string?>> LocalAsync(ItemRow item, bool storyPoints, CancellationToken ct) => new(StringComparer.Ordinal)
    {
        [JiraField.Title] = JiraValues.Title(item.Title, item.Key),
        [JiraField.Description] = JiraValues.Description(item.Description),
        [JiraField.Status] = JiraValues.Status(item.Status),
        [JiraField.Assignee] = item.AssigneePersonId is { } p ? await directory.JiraAccountOfAsync(item.WorkspaceId, p, ct) : null,
        [JiraField.Priority] = JiraValues.Priority(item.Priority),
        [JiraField.Due] = JiraValues.Due(item.DueAt),
        [JiraField.Estimate] = JiraValues.Estimate(item.EstimateSeconds),
        [JiraField.StoryPoints] = storyPoints ? JiraValues.Points(item.StoryPoints) : null,
        [JiraField.Labels] = JiraValues.Labels(item.Labels),
    };

    private async Task<Guid?> PersonAsync(Guid workspaceId, JiraPerson? person, CancellationToken ct) =>
        person is null ? null : await directory.EnsureJiraPersonAsync(workspaceId, person.AccountId, person.DisplayName, person.Email, ct);
}
