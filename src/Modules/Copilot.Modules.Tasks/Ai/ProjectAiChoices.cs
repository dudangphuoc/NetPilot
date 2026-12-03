using Copilot.Cqrs;
using Copilot.Modules.Providers.Connections;
using Copilot.Modules.Providers.Persistence;

namespace Copilot.Modules.Tasks.Ai;

public sealed class ProjectAiChoices(IMediator mediator)
{
    public async Task<string> RequireModelAsync(Guid workspaceId, Guid connectionId, string? model, CancellationToken ct)
    {
        var connection = (await mediator.Query(new ListConnectionsQuery(workspaceId), ct))
            .FirstOrDefault(c => c.Id == connectionId && c.OwnerKind == OwnerKind.Workspace && c.WorkspaceId == workspaceId && c.Protocol == ProviderProtocol.Chat)
            ?? throw new InvalidArgumentException("TASKS_PROJECT_AI_CONNECTION", "The connection is not a chat connection of this project",
                new Dictionary<string, string> { ["connection_id"] = "Pick a chat connection created in this project" });
        var picked = string.IsNullOrWhiteSpace(model) ? connection.DefaultModel : model.Trim();
        var offered = (await mediator.Query(new ListMyModelsQuery(workspaceId), ct))
            .Where(m => m.OwnerKind == OwnerKind.Workspace && m.Connection == connection.Name).Select(m => m.Model).Append(connection.DefaultModel);
        return offered.Contains(picked, StringComparer.Ordinal) ? picked
            : throw new InvalidArgumentException("TASKS_PROJECT_AI_MODEL", $"The connection does not offer the model {picked}",
                new Dictionary<string, string> { ["model"] = "Pick a model of this connection" });
    }

    public async Task<bool> UserHasChatAsync(Guid workspaceId, CancellationToken ct) =>
        (await mediator.Query(new ListMyModelsQuery(workspaceId), ct)).Any(m => m.OwnerKind == OwnerKind.User);
}
