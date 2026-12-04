using System.Security.Cryptography;
using System.Text;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Global;

[Access(AccessKind.Authenticated)]
public sealed record SaveGlobalJiraConnectionCommand(Guid? Id, string Name, string BaseUrl, string AuthEmail, string? ApiToken, string? WebhookSecret,
    int PollMinutes = 0) : ICommand<Guid>
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Id = ").Append(Id).Append(", Name = ").Append(Name).Append(", BaseUrl = ").Append(BaseUrl);
        return true;
    }
}

public sealed class SaveGlobalJiraConnectionCommandHandler(IWriteSession db, IntegrationsAdmin admin, ICurrentUser user, SecretBox box, JiraOptions options,
    IClock clock) : ICommandHandler<SaveGlobalJiraConnectionCommand, Guid>
{
    public async ValueTask<Guid> Handle(SaveGlobalJiraConnectionCommand command, CancellationToken ct)
    {
        await admin.RequireAsync(ct);
        var c = JiraConnectionRules.Normalize(command, options);
        var id = c.Id ?? Ids.New();
        if (await db.GlobalNameTakenAsync(c.Name, id, ct))
            throw new ConflictException("TASKS_JIRA_CONNECTION_NAME_TAKEN", $"Another Jira connection is already called {c.Name}");
        var owner = GlobalIntegrations.OwnerId;
        var now = clock.UtcNow;
        if (c.Id is null)
        {
            await db.GlobalInsertAsync(id, c.Name, c.BaseUrl, c.AuthEmail, box.Seal(c.ApiToken!, owner), box.Seal(c.WebhookSecret ?? Unguessable(), owner),
                c.WebhookSecret is not null, c.PollMinutes, box.CurrentVersion, user.UserId, now, ct);
            return id;
        }
        var stored = await db.GlobalGetAsync(id, ct) ?? throw NotFound();
        if (!string.Equals(stored.BaseUrl, c.BaseUrl, StringComparison.OrdinalIgnoreCase))
        {
            if (c.ApiToken is null)
                throw new ValidationException(new Dictionary<string, string> { ["api_token"] = "Enter the API token again when the site changes" });
            if (await db.GlobalHasLinksAsync(id, now, ct))
                throw new ConflictException("TASKS_JIRA_SITE_CHANGE_HAS_LINKS",
                    "Projects already mirror Jira issues of this site through this connection (or a sync is running); create a new connection for the other site");
        }
        var token = c.ApiToken ?? box.Open(stored.Secret, stored.KeyVersion, owner);
        var hook = c.WebhookSecret ?? box.Open(stored.WebhookSecret, stored.KeyVersion, owner);
        var (webhook, poll) = (c.WebhookSecret is not null || stored.Webhook, c.PollMinutes == 0 ? stored.PollMinutes : c.PollMinutes);
        if (await db.GlobalUpdateAsync(id, c.Name, c.BaseUrl, c.AuthEmail, box.Seal(token, owner), box.Seal(hook, owner), webhook, poll, box.CurrentVersion, now,
                ct) is null)
            throw NotFound();
        return id;
    }

    private static string Unguessable() => RandomNumberGenerator.GetHexString(48, lowercase: true);

    public static NotFoundException NotFound() => new("TASKS_JIRA_CONNECTION_NOT_FOUND", "No such Jira connection");
}
