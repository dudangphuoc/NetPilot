namespace Copilot.Modules.Knowledge.Persistence;

public sealed record StoreRow(Guid Id, Guid? WorkspaceId, string Kind, string Name, string Endpoint, string Collection, string SecretHint, bool IsDefault,
    DateTimeOffset CreatedAt, int Workspaces);
