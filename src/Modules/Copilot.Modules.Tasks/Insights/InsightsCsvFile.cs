namespace Copilot.Modules.Tasks.Insights;

public sealed record InsightsCsvFile(Guid FileId, string Name, byte[] Content);
