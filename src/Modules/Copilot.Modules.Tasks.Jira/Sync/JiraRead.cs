using Copilot.Modules.Tasks.Jira.Client;
using Copilot.Modules.Tasks.Jira.Persistence;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed class JiraRead(JiraClient client, JiraConnectionRow connection, JiraClaim claim, IReadOnlyList<string> fields, JiraTally tally)
{
    public JiraClient Client => client;
    public JiraConnectionRow Connection => connection;
    public JiraClaim Claim => claim;
    public IReadOnlyList<string> Fields => fields;
    public JiraTally Tally => tally;
    public int Count { get; set; }
    public DateTimeOffset? Seen { get; private set; }

    public void Saw(DateTimeOffset updated) => Seen = Seen is { } s && s > updated ? s : updated;
}
