using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraPushTarget(ItemRow Item, JiraConnectionRow Connection, JiraLinkRow? Link, string? ProjectKey);
