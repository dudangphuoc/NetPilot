namespace Copilot.Modules.Tasks.Views;

public sealed record ViewRow(Guid Id, Guid WorkspaceId, Guid ProjectId, string Name, string Layout, int Position, string Config, Guid? CreatedBy,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
