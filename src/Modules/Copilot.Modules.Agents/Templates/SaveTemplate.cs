using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Agents.Definitions;
using Copilot.Modules.Agents.Persistence;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Agents.Templates;

/// <summary>Add a new version of a prompt template (partial `{{> key}}`); versions are immutable, the latest is
/// used.</summary>
[RequiresPermission("agent.write")]
public sealed record SaveTemplateCommand(Guid WorkspaceId, string Key, string Body) : ICommand<int>;

/// <summary>Handles <see cref="SaveTemplateCommand"/>.</summary>
public sealed class SaveTemplateCommandHandler(IWriteSession db, IClock clock, ICurrentUser user) : ICommandHandler<SaveTemplateCommand, int>
{
    public async ValueTask<int> Handle(SaveTemplateCommand c, CancellationToken ct)
    {
        AgentRules.RequireTemplate(c.Key, c.Body);
        var version = await db.MaxTemplateVersionAsync(c.WorkspaceId, c.Key, ct) + 1;
        await db.InsertTemplateAsync(Ids.New(), c.WorkspaceId, c.Key, version, c.Body, user.UserId, clock.UtcNow, ct);
        return version;
    }
}
