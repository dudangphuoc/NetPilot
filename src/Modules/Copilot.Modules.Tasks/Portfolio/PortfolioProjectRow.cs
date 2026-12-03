namespace Copilot.Modules.Tasks.Portfolio;

public sealed record PortfolioProjectRow(Guid ProjectId, Guid WorkspaceId, string Key, string Name, string Role, DateTimeOffset? ClosedAt);
