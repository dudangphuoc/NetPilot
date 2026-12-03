using System.Text;

namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraLegacyConnectionRow(Guid Id, Guid WorkspaceId, string Name, string BaseUrl, string AuthEmail, byte[] Secret, int KeyVersion,
    byte[]? WebhookSecret, int? WebhookKeyVersion, Guid? CreatedBy)
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Id = ").Append(Id).Append(", WorkspaceId = ").Append(WorkspaceId).Append(", BaseUrl = ").Append(BaseUrl);
        return true;
    }
}
