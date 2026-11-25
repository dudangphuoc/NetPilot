using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Agents.Persistence;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Agents.Definitions;

/// <summary>Create or edit the draft of an agent: the draft is the next version; published versions never
/// change.</summary>
[RequiresPermission("agent.write")]
public sealed record SaveAgentDraftCommand(Guid WorkspaceId, string Key, string Name, string Description, AgentSpec Spec) : ICommand<int>;

/// <summary>Handles <see cref="SaveAgentDraftCommand"/>.</summary>
public sealed class SaveAgentDraftCommandHandler(IWriteSession db, IClock clock, ICurrentUser user) : ICommandHandler<SaveAgentDraftCommand, int>
{
    public async ValueTask<int> Handle(SaveAgentDraftCommand c, CancellationToken ct)
    {
        AgentRules.Require(c.Key, c.Name, c.Description, c.Spec);
        var spec = AgentRules.Serialize(c.Spec);
        if (await db.GetDraftAsync(c.WorkspaceId, c.Key, ct) is { } draft)
        {
            await db.UpdateDraftAsync(c.WorkspaceId, c.Key, c.Name.Trim(), c.Description.Trim(), spec, clock.UtcNow, ct);
            return draft.Version;
        }
        var version = await db.MaxVersionAsync(c.WorkspaceId, c.Key, ct) + 1;
        await db.InsertDefinitionAsync(Ids.New(), c.WorkspaceId, c.Key, version, c.Name.Trim(), c.Description.Trim(), spec, user.UserId, clock.UtcNow, ct);
        return version;
    }
}
