namespace Copilot.Modules.Tasks.Extensibility;

public sealed record TaskItemRelease(Guid ItemId, string Version, string Title, string Status, DateTimeOffset? PublishedAt);
