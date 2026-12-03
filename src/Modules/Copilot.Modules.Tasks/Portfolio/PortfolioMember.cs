namespace Copilot.Modules.Tasks.Portfolio;

public sealed record PortfolioMember(Guid UserId, string Name, string Email, string Status, Guid ProjectId, string ProjectKey, string ProjectName, string Role,
    DateTimeOffset AddedAt);
