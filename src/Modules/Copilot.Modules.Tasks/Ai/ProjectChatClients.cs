using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Tasks.Access;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tasks.Ai;

public sealed class ProjectChatClients(IReadSession db, IChatClient chat, ProjectAiChoices choices)
{
    public async Task<IChatClient> ForProjectAsync(Guid workspaceId, Guid projectId, Guid? userId, CancellationToken ct)
    {
        var ai = await db.ProjectAiGetAsync(workspaceId, projectId, ct) ?? throw ProjectAccess.NotFound();
        if (ai.BotConnectionId is { } connection && ai.BotModel is { Length: > 0 } model)
            return new ProjectChatClient(chat, new ProviderScope(workspaceId, userId, Model: model, ConnectionId: connection));
        if (await db.AiDefaultGetAsync(ct) is { ConnectionId: { } shared, Model: { Length: > 0 } sharedModel })
            return new ProjectChatClient(chat, new ProviderScope(workspaceId, userId, Model: sharedModel, ConnectionId: shared));
        if (userId is null || !await choices.UserHasChatAsync(workspaceId, ct)) throw ProjectAiMissing();
        return new ProjectChatClient(chat, new ProviderScope(workspaceId, userId));
    }

    public static PreconditionException ProjectAiMissing() =>
        new("TASKS_PROJECT_AI_MISSING", "The project has no AI provider; an integrations admin picks the default connection and model in Global settings");
}
