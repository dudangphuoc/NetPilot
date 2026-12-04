namespace Copilot.Modules.Tasks.Public;

public sealed record PublicReport(Guid Id, string LayoutKey, DateOnly PeriodStart, DateOnly PeriodEnd, DateTimeOffset PublishedAt);
