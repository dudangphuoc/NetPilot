namespace Copilot.Modules.Tasks.Quality.Portfolio;

public sealed record PortfolioDoneRow(Guid ItemId, Guid ProjectId, string ProjectKey, string ProjectName, Guid? PersonId, Guid? AssigneeUserId,
    string? AssigneeName, DateTimeOffset DoneAt, DateTimeOffset? StartedAt, int Reopens, DateOnly? Commitment, Guid? SprintId, string? SprintName,
    DateOnly? SprintStartsOn);
