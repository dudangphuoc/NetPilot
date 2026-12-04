using System.Text;

namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraGlobalSecretRow(Guid Id, string Name, string BaseUrl, string AuthEmail, byte[] Secret, byte[] WebhookSecret, int KeyVersion,
    bool Webhook, int PollMinutes)
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Id = ").Append(Id).Append(", Name = ").Append(Name).Append(", BaseUrl = ").Append(BaseUrl);
        return true;
    }
}
