using Copilot.Cqrs;
using Copilot.Modules.Providers.Connections;
using Copilot.Modules.Providers.Persistence;

namespace Copilot.Modules.Tasks.Ai;

public sealed class ProjectAiChoices(IMediator mediator)
{
    public async Task<string> RequireModelAsync(Guid? workspaceId, Guid connectionId, string? model, CancellationToken ct)
    {
        var connection = (await mediator.Query(new ListConnectionsQuery(workspaceId), ct))
            .FirstOrDefault(c => c.Id == connectionId && c.Protocol == ProviderProtocol.Chat
                && (c.OwnerKind == OwnerKind.Instance || c.OwnerKind == OwnerKind.Workspace && c.WorkspaceId == workspaceId))
            ?? throw new InvalidArgumentException("TASKS_PROJECT_AI_CONNECTION", "The connection is not a shared chat connection",
                new Dictionary<string, string> { ["connection_id"] = "Pick a shared chat connection" });
        if (connection.OwnerKind != OwnerKind.Instance)
            throw new InvalidArgumentException("TASKS_AI_INSTANCE_ONLY", "Projects use the shared AI connections managed in the Admin Dashboard",
                new Dictionary<string, string> { ["connection_id"] = "Pick a shared chat connection" });
        var picked = string.IsNullOrWhiteSpace(model) ? connection.DefaultModel : model.Trim();
        var offered = (await mediator.Query(new ListMyModelsQuery(workspaceId), ct))
            .Where(m => m.OwnerKind == connection.OwnerKind && m.Connection == connection.Name).Select(m => m.Model).Append(connection.DefaultModel);
        return offered.Contains(picked, StringComparer.Ordinal) ? picked
            : throw new InvalidArgumentException("TASKS_PROJECT_AI_MODEL", $"The connection does not offer the model {picked}",
                new Dictionary<string, string> { ["model"] = "Pick a model of this connection" });
    }

    public async Task<bool> UserHasChatAsync(Guid workspaceId, CancellationToken ct) =>
        (await mediator.Query(new ListMyModelsQuery(workspaceId), ct)).Any(m => m.OwnerKind == OwnerKind.User);
}
