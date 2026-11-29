using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Agents.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Agents.Definitions;

[RequiresPermission("agent.write")]
public sealed record PublishAgentCommand(Guid WorkspaceId, string Key) : ICommand<int>;

public sealed class PublishAgentCommandHandler(IWriteSession db, IClock clock, ITemplateRenderer renderer) : ICommandHandler<PublishAgentCommand, int>
{
    public async ValueTask<int> Handle(PublishAgentCommand c, CancellationToken ct)
    {
        var draft = await db.GetDraftAsync(c.WorkspaceId, c.Key, ct) ?? throw new PreconditionException("AGENT_NO_DRAFT", $"Agent '{c.Key}' has no draft to publish");
        var partials = (await db.LatestTemplatesAsync(c.WorkspaceId, ct)).ToDictionary(t => t.Key, t => t.Body);
        try { renderer.Render(AgentRules.Deserialize(draft.Spec).Instructions, new JsonObject(), partials); }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new PreconditionException("AGENT_TEMPLATE_INVALID", e.Message);
        }
        await db.PublishDraftAsync(c.WorkspaceId, c.Key, clock.UtcNow, ct);
        return draft.Version;
    }
}
