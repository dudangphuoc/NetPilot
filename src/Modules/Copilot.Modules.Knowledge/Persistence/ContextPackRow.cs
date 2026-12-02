namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ContextPackRow(Guid Id, string Layer, Guid? WorkspaceId, Guid? OwnerUserId, string Name, string Title, string Description, bool AutoInject,
    string McpServer, int Version, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, int Items, int StaleItems, int Connectors);
