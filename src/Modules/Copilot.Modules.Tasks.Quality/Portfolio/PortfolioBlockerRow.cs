namespace Copilot.Modules.Tasks.Quality.Portfolio;

public sealed record PortfolioBlockerRow(Guid ItemId, Guid ProjectId, string ProjectKey, string ProjectName, Guid? PersonId, Guid? AssigneeUserId,
    string? AssigneeName, DateTimeOffset Since);
