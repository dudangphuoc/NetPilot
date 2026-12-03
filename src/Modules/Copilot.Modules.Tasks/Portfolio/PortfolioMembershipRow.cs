namespace Copilot.Modules.Tasks.Portfolio;

public sealed record PortfolioMembershipRow(Guid UserId, Guid ProjectId, string ProjectKey, string ProjectName, string Role, DateTimeOffset AddedAt);
