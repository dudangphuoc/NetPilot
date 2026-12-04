using System.Text;

namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraConnectionRow(Guid Id, Guid WorkspaceId, string Name, string BaseUrl, string AuthEmail, byte[] Secret, int KeyVersion, string Jql,
    string StoryPointField, string IssueType, string Cron, string Timezone, bool Enabled, DateTimeOffset? Cursor, DateTimeOffset UpdatedAt,
    int PollMinutes, string SyncScope)
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Id = ").Append(Id).Append(", WorkspaceId = ").Append(WorkspaceId).Append(", Name = ").Append(Name).Append(", BaseUrl = ").Append(BaseUrl);
        return true;
    }
}
