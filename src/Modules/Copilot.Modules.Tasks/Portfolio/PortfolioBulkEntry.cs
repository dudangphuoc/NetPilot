namespace Copilot.Modules.Tasks.Portfolio;

public sealed record PortfolioBulkEntry(Guid ProjectId, Guid? UserId, string Email, string Reason);
