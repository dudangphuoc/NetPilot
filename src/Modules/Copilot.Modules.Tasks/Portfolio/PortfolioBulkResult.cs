namespace Copilot.Modules.Tasks.Portfolio;

public sealed record PortfolioBulkResult(List<PortfolioBulkEntry> Applied, List<PortfolioBulkEntry> Skipped)
{
    public const string Owner = "owner";
    public const string NotMember = "not_member";
    public const string AlreadyMember = "already_member";
}
